using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NerdLandia.Tests.Shared;

/// <summary>
/// Fake Steam store, Steam Web API and the IGDB <c>external_games</c> lookup. Store payloads were recorded from the
/// real endpoints (Elden Ring, Dota 2); Web API payloads are synthetic (Valve's documented example SteamID, no
/// personal data) because they need a key.
/// </summary>
public static partial class SteamBackends
{
    public const long EldenRingAppId = 1245620;
    public const long EldenRingGameId = 119133;
    public const long DotaAppId = 570;

    /// <summary>Public profile with the 5 games of <c>steam/owned_games.json</c> (4 on IGDB, 1 unknown).</summary>
    public const string PublicId = "76561197960287930";
    public const string PublicVanity = "exemplo";

    /// <summary>Profile whose community visibility is private.</summary>
    public const string PrivateProfileId = "76561197960287931";

    /// <summary>Public profile whose game details are private (GetOwnedGames answers an empty response).</summary>
    public const string PrivateGamesId = "76561197960287932";

    /// <summary>Public profile with <see cref="BigLibrarySize"/> synthetic games, all known to the fake IGDB.</summary>
    public const string BigLibraryId = "76561197960287933";
    public const int BigLibrarySize = 1100;

    /// <summary>Synthetic app ids start here; the fake IGDB "knows" all of them.</summary>
    public const long SyntheticAppIdBase = 5_000_000_000;

    public static FakeHttpHandler Store() => new FakeHttpHandler()
        .On(r => r.Path.EndsWith("/api/appdetails", StringComparison.Ordinal) && r.HasQuery("appids", "1245620"), _ => FakeHttpHandler.Json(Fixtures.Read("steam/appdetails_1245620.json")))
        .On(r => r.Path.EndsWith("/api/appdetails", StringComparison.Ordinal) && r.HasQuery("appids", "570"), _ => FakeHttpHandler.Json(Fixtures.Read("steam/appdetails_570.json")))
        .On(r => r.Path.EndsWith("/api/appdetails", StringComparison.Ordinal), r => FakeHttpHandler.Json($$$"""{"{{{Query(r, "appids")}}}":{"success":false}}"""))
        .On(r => r.Path.Contains("/IStoreBrowseService/GetItems", StringComparison.Ordinal) && Uri.UnescapeDataString(r.Query).Contains("1245620", StringComparison.Ordinal), _ => FakeHttpHandler.Json(Fixtures.Read("steam/storebrowse_reviews_1245620.json")))
        .On(r => r.Path.Contains("/IStoreBrowseService/GetItems", StringComparison.Ordinal), _ => FakeHttpHandler.Json("""{"response":{"store_items":[{"item_type":0,"id":1,"success":1,"visible":true}]}}"""))
        .On(r => r.Path.Contains("/GetNumberOfCurrentPlayers", StringComparison.Ordinal) && r.HasQuery("appid", "1245620"), _ => FakeHttpHandler.Json(Fixtures.Read("steam/current_players.json")))
        .On(r => r.Path.Contains("/GetNumberOfCurrentPlayers", StringComparison.Ordinal), _ => FakeHttpHandler.Json(Fixtures.Read("steam/current_players_not_found.json")));

    /// <param name="ownedGames">SteamID64 → GetOwnedGames payload; tests may change it between imports.</param>
    public static FakeHttpHandler WebApi(IDictionary<string, string> ownedGames) => new FakeHttpHandler()
        .On(r => r.Path.Contains("/ResolveVanityURL", StringComparison.Ordinal), r => FakeHttpHandler.Json(Query(r, "vanityurl") switch
        {
            PublicVanity => Fixtures.Read("steam/resolve_vanity_ok.json"),
            "grande" => $$$"""{"response":{"steamid":"{{{BigLibraryId}}}","success":1}}""",
            _ => Fixtures.Read("steam/resolve_vanity_no_match.json"),
        }))
        .On(r => r.Path.Contains("/GetPlayerSummaries", StringComparison.Ordinal), r => FakeHttpHandler.Json(Query(r, "steamids") switch
        {
            PublicId => Fixtures.Read("steam/player_summaries.json"),
            PrivateProfileId => PlayerSummary(PrivateProfileId, visibility: 1),
            PrivateGamesId or BigLibraryId => PlayerSummary(Query(r, "steamids"), visibility: 3),
            _ => Fixtures.Read("steam/player_summaries_empty.json"),
        }))
        .On(r => r.Path.Contains("/GetOwnedGames", StringComparison.Ordinal), r => FakeHttpHandler.Json(
            ownedGames.TryGetValue(Query(r, "steamid"), out var json) ? json : Fixtures.Read("steam/owned_games_private.json")));

    public static Dictionary<string, string> DefaultOwnedGames() => new()
    {
        [PublicId] = Fixtures.Read("steam/owned_games.json"),
        [PrivateGamesId] = Fixtures.Read("steam/owned_games_private.json"),
        [BigLibraryId] = OwnedGames(Enumerable.Range(0, BigLibrarySize).Select(i => (SyntheticAppIdBase + i, BigLibrarySize - i))),
    };

    /// <summary>A GetOwnedGames payload; playtimes in minutes.</summary>
    public static string OwnedGames(IEnumerable<(long AppId, int Minutes)> games)
    {
        var list = new JsonArray([.. games.Select(g => (JsonNode)new JsonObject
        {
            ["appid"] = g.AppId,
            ["name"] = string.Create(CultureInfo.InvariantCulture, $"App {g.AppId}"),
            ["playtime_forever"] = g.Minutes,
        })]);
        return new JsonObject { ["response"] = new JsonObject { ["game_count"] = list.Count, ["games"] = list } }.ToJsonString();
    }

    /// <summary>
    /// IGDB <c>external_games</c>: rows from the recorded fixture for real app ids, a synthetic game for every
    /// synthetic app id (IGDB id = app id), nothing for anything else.
    /// </summary>
    public static HttpResponseMessage IgdbExternalGames(RecordedRequest request)
    {
        var recorded = JsonNode.Parse(Fixtures.Read("igdb/external_games_steam.json"))!.AsArray();
        var rows = new JsonArray();
        foreach (var uid in Uids().Matches(request.Body).Select(m => m.Groups[1].Value))
        {
            var row = recorded.FirstOrDefault(r => r!["uid"]!.GetValue<string>() == uid);
            if (row is not null)
            {
                rows.Add(row.DeepClone());
            }
            else if (long.Parse(uid, CultureInfo.InvariantCulture) >= SyntheticAppIdBase)
            {
                rows.Add(new JsonObject
                {
                    ["uid"] = uid,
                    ["game"] = new JsonObject
                    {
                        ["id"] = long.Parse(uid, CultureInfo.InvariantCulture),
                        ["name"] = $"Jogo {uid}",
                        ["cover"] = new JsonObject { ["image_id"] = $"c{uid}" },
                        ["genres"] = new JsonArray(new JsonObject { ["id"] = 32, ["name"] = "Indie" }),
                    },
                });
            }
        }

        return FakeHttpHandler.Json(rows.ToJsonString());
    }

    private static string PlayerSummary(string steamId, int visibility) => JsonSerializer.Serialize(new
    {
        response = new { players = new[] { new { steamid = steamId, communityvisibilitystate = visibility, personaname = "Exemplo" } } },
    });

    private static string Query(RecordedRequest request, string key) =>
        System.Web.HttpUtility.ParseQueryString(request.Query)[key] ?? string.Empty;

    [GeneratedRegex("\"([0-9]+)\"")]
    private static partial Regex Uids();
}
