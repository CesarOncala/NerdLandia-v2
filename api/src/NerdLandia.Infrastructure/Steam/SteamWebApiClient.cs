using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;
using NerdLandia.Application.Steam;
using NerdLandia.Infrastructure.Catalog;

namespace NerdLandia.Infrastructure.Steam;

/// <summary>
/// Official Steam Web API (needs <see cref="SteamOptions.ApiKey"/>). Only public profile data is read.
/// The key travels in the query string as Steam requires; HttpClientFactory logging redacts query strings
/// (.NET 9+ default), and error messages never include the URL.
/// </summary>
internal sealed partial class SteamWebApiClient(
    HttpClient http,
    IOptions<SteamOptions> options,
    ILogger<SteamWebApiClient> logger) : ISteamWebApi
{
    public const string BaseUrl = "https://api.steampowered.com/";
    private const int PublicVisibility = 3;

    public async Task<string?> ResolveVanityUrlAsync(string vanityName, CancellationToken cancellationToken)
    {
        return await GetAsync($"ISteamUser/ResolveVanityURL/v1/?vanityurl={Uri.EscapeDataString(vanityName)}&url_type=1", ParseResolveVanity, cancellationToken);
    }

    public async Task<SteamProfileSummary?> GetProfileAsync(string steamId, CancellationToken cancellationToken)
    {
        return await GetAsync($"ISteamUser/GetPlayerSummaries/v2/?steamids={Uri.EscapeDataString(steamId)}", json => ParsePlayerSummary(json, steamId), cancellationToken);
    }

    public async Task<IReadOnlyList<SteamOwnedGame>?> GetOwnedGamesAsync(string steamId, CancellationToken cancellationToken)
    {
        return await GetAsync(
            $"IPlayerService/GetOwnedGames/v1/?steamid={Uri.EscapeDataString(steamId)}&include_appinfo=1&include_played_free_games=1",
            ParseOwnedGames,
            cancellationToken);
    }

    /// <summary><c>{"response": {"steamid": "...", "success": 1}}</c>; success 42 = no match.</summary>
    internal static string? ParseResolveVanity(string json)
    {
        using var document = JsonDocument.Parse(json);
        var response = document.RootElement.GetProperty("response");
        return response.TryGetProperty("success", out var success) && success.TryGetInt32(out var code) && code == 1
            && response.TryGetProperty("steamid", out var id) && id.GetString() is { Length: > 0 } steamId
                ? steamId
                : null;
    }

    internal static SteamProfileSummary? ParsePlayerSummary(string json, string steamId)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.GetProperty("response").TryGetProperty("players", out var players)
            || players.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var player in players.EnumerateArray())
        {
            if (player.TryGetProperty("steamid", out var id) && id.GetString() == steamId)
            {
                var visibility = player.TryGetProperty("communityvisibilitystate", out var state) && state.TryGetInt32(out var v) ? v : 0;
                return new SteamProfileSummary(steamId, visibility == PublicVisibility);
            }
        }

        return null;
    }

    /// <summary><c>{"response": {"game_count": n, "games": [...]}}</c>; private libraries come back as <c>{"response": {}}</c>.</summary>
    internal static IReadOnlyList<SteamOwnedGame>? ParseOwnedGames(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.GetProperty("response").TryGetProperty("games", out var games)
            || games.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var result = new List<SteamOwnedGame>(games.GetArrayLength());
        foreach (var game in games.EnumerateArray())
        {
            if (!game.TryGetProperty("appid", out var appId) || !appId.TryGetInt64(out var id) || id <= 0)
            {
                continue;
            }

            var name = game.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
            var minutes = game.TryGetProperty("playtime_forever", out var p) && p.TryGetInt32(out var m) ? Math.Max(m, 0) : 0;
            result.Add(new SteamOwnedGame(id, name, minutes));
        }

        return result;
    }

    private async Task<T> GetAsync<T>(string pathAndQuery, Func<string, T> parse, CancellationToken cancellationToken)
    {
        var key = options.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ServiceUnavailableException("steam_not_configured", "A importação da Steam não está configurada neste servidor.");
        }

        var url = string.Create(CultureInfo.InvariantCulture, $"{BaseUrl}{pathAndQuery}&key={Uri.EscapeDataString(key)}");
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogSteamError(pathAndQuery.Split('?')[0], (int)response.StatusCode);
                throw new ServiceUnavailableException("steam_unavailable", "A Steam não respondeu como esperado. Tente novamente em instantes.");
            }

            return parse(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex, cancellationToken) || ex is KeyNotFoundException or InvalidOperationException)
        {
            LogSteamError(pathAndQuery.Split('?')[0], 0);
            throw new ServiceUnavailableException("steam_unavailable", "A Steam está indisponível no momento. Tente novamente em instantes.", ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Steam Web API call {Endpoint} failed (HTTP {Status}, 0 = transport error)")]
    private partial void LogSteamError(string endpoint, int status);
}
