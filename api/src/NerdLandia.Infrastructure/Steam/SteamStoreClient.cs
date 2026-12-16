using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Steam;

namespace NerdLandia.Infrastructure.Steam;

/// <summary>
/// Steam's public, unauthenticated store endpoints (unofficial but widely used; see ADR 0006):
/// <list type="bullet">
/// <item><c>store.steampowered.com/api/appdetails</c>: price (BRL) and the pt-BR short description;</item>
/// <item><c>api.steampowered.com/IStoreBrowseService/GetItems</c>: the review summary with Steam's pt-BR label
/// (the classic <c>/appreviews</c> endpoint now redirects to the store home page);</item>
/// <item><c>api.steampowered.com/ISteamUserStats/GetNumberOfCurrentPlayers</c>: players right now.</item>
/// </list>
/// </summary>
internal sealed partial class SteamStoreClient(HttpClient http, SteamThrottle throttle, IOptions<SteamOptions> options) : ISteamStore
{
    public const string StoreBaseUrl = "https://store.steampowered.com/";
    public const string ApiBaseUrl = "https://api.steampowered.com/";

    private readonly SteamOptions _options = options.Value;

    public async Task<SteamAppDetails?> GetAppDetailsAsync(long appId, CancellationToken cancellationToken)
    {
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{StoreBaseUrl}api/appdetails?appids={appId}&cc={Uri.EscapeDataString(_options.CountryCode)}&l={Uri.EscapeDataString(_options.Language)}");
        return ParseAppDetails(await GetStringAsync(url, cancellationToken), appId);
    }

    public async Task<SteamReviewsDto?> GetReviewsAsync(long appId, CancellationToken cancellationToken)
    {
        var input = JsonSerializer.Serialize(new
        {
            ids = new[] { new { appid = appId } },
            context = new { language = _options.Language, country_code = _options.CountryCode.ToUpperInvariant() },
            data_request = new { include_reviews = true },
        });
        var url = $"{ApiBaseUrl}IStoreBrowseService/GetItems/v1/?input_json={Uri.EscapeDataString(input)}";
        return ParseReviews(await GetStringAsync(url, cancellationToken));
    }

    public async Task<int?> GetCurrentPlayersAsync(long appId, CancellationToken cancellationToken)
    {
        var url = string.Create(CultureInfo.InvariantCulture, $"{ApiBaseUrl}ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid={appId}");
        return ParseCurrentPlayers(await GetStringAsync(url, cancellationToken));
    }

    /// <summary><c>{"&lt;appId&gt;": {"success": true, "data": {...}}}</c>; <c>success: false</c> means "not in the store".</summary>
    internal static SteamAppDetails? ParseAppDetails(string json, long appId)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty(appId.ToString(CultureInfo.InvariantCulture), out var entry)
            || !entry.TryGetProperty("success", out var success)
            || success.ValueKind != JsonValueKind.True)
        {
            return null;
        }

        if (!entry.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("appdetails: success without data.");
        }

        var isFree = data.TryGetProperty("is_free", out var free) && free.ValueKind == JsonValueKind.True;
        var description = data.TryGetProperty("short_description", out var text) && text.ValueKind == JsonValueKind.String
            ? StripHtml(text.GetString())
            : null;
        return new SteamAppDetails(isFree, isFree ? null : ParsePrice(data), description);
    }

    /// <summary>Steam prices are integer cents.</summary>
    internal static SteamPriceDto? ParsePrice(JsonElement data)
    {
        if (!data.TryGetProperty("price_overview", out var price) || price.ValueKind != JsonValueKind.Object
            || !price.TryGetProperty("currency", out var currency) || currency.GetString() is not { Length: > 0 } code
            || !TryGetInt64(price, "initial", out var initial)
            || !TryGetInt64(price, "final", out var final))
        {
            return null;
        }

        var discount = TryGetInt64(price, "discount_percent", out var percent) ? (int)Math.Clamp(percent, 0, 100) : 0;
        return new SteamPriceDto(code, initial / 100m, final / 100m, discount);
    }

    /// <summary>Uses the review summary over every language (what the store page shows first).</summary>
    internal static SteamReviewsDto? ParseReviews(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("response", out var response)
            || !response.TryGetProperty("store_items", out var items)
            || items.ValueKind != JsonValueKind.Array
            || items.GetArrayLength() == 0
            || !items[0].TryGetProperty("reviews", out var reviews)
            || !reviews.TryGetProperty("summary_filtered", out var summary)
            || !TryGetInt64(summary, "review_count", out var total)
            || total <= 0
            || !summary.TryGetProperty("review_score_label", out var label)
            || label.GetString() is not { Length: > 0 } text)
        {
            return null;
        }

        var positive = TryGetInt64(summary, "percent_positive", out var percent) ? (int)Math.Clamp(percent, 0, 100) : 0;
        return new SteamReviewsDto(text, positive, (int)Math.Min(total, int.MaxValue));
    }

    /// <summary><c>{"response": {"player_count": 123, "result": 1}}</c>; any other result means "no data".</summary>
    internal static int? ParseCurrentPlayers(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("response", out var response)
            && TryGetInt64(response, "result", out var result) && result == 1
            && TryGetInt64(response, "player_count", out var count) && count >= 0
                ? (int)Math.Min(count, int.MaxValue)
                : null;
    }

    /// <summary>Removes tags, decodes entities and collapses whitespace; blank becomes null.</summary>
    internal static string? StripHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text = LineBreaks().Replace(html, " ");
        text = Tags().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = Spaces().Replace(text, " ").Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>Steam returns numbers as JSON numbers or, sometimes, as strings.</summary>
    private static bool TryGetInt64(JsonElement element, string name, out long value)
    {
        value = 0;
        if (!element.TryGetProperty(name, out var property))
        {
            return false;
        }

        return property.ValueKind switch
        {
            JsonValueKind.Number => property.TryGetInt64(out value),
            JsonValueKind.String => long.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value),
            _ => false,
        };
    }

    private Task<string> GetStringAsync(string url, CancellationToken cancellationToken) =>
        throttle.RunAsync(
            async ct =>
            {
                using var response = await http.GetAsync(url, ct);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(ct);
            },
            cancellationToken);

    [GeneratedRegex("<br\\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreaks();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex("\\s+")]
    private static partial Regex Spaces();
}
