using System.Net;
using System.Text.Json;

namespace NerdLandia.Tests.Shared;

/// <summary>Fake TMDb, IGDB and Twitch backends wired with the recorded fixtures.</summary>
public static class CatalogBackends
{
    public const long MovieId = 155;
    public const long TvId = 1399;
    public const long GameId = 7346;

    public static FakeHttpHandler Tmdb() => new FakeHttpHandler()
        .On(r => r.Path.EndsWith("/movie/155", StringComparison.Ordinal) && r.HasQuery("language", "en-US"), _ => FakeHttpHandler.Json(Fixtures.Read("tmdb/movie_155_en.json")))
        .OnPath("/movie/155", "tmdb/movie_155.json")
        .OnPath("/tv/1399", "tmdb/tv_1399.json")
        .OnPath("/trending/movie/week", "tmdb/trending_movie.json")
        .OnPath("/trending/tv/week", "tmdb/trending_tv.json")
        .OnPath("/search/multi", "tmdb/search_multi_batman.json")
        .OnPath("/search/movie", "tmdb/search_movie_batman.json")
        .OnPath("/search/tv", "tmdb/search_multi_batman.json")
        .OnPath("/genre/movie/list", "tmdb/genre_movie.json")
        .OnPath("/genre/tv/list", "tmdb/genre_tv.json")
        .On(_ => true, _ => FakeHttpHandler.Json(Fixtures.Read("tmdb/not_found.json"), HttpStatusCode.NotFound));

    public static FakeHttpHandler Igdb() => new FakeHttpHandler()
        .OnPath("/popularity_primitives", "igdb/popularity_primitives.json")
        .OnPath("/games", "igdb/search_zelda.json", r => r.Body.StartsWith("search", StringComparison.Ordinal))
        .OnPath("/games", "igdb/game_7346.json", r => r.Body.Contains("where id = 7346;", StringComparison.Ordinal))
        .OnPath("/games", "igdb/game_119133.json", r => r.Body.Contains("where id = 119133;", StringComparison.Ordinal))
        .On(r => r.Path.EndsWith("/external_games", StringComparison.Ordinal), SteamBackends.IgdbExternalGames)
        .OnPath("/games", "igdb/trending_games.json", r => r.Body.Contains("where id = (", StringComparison.Ordinal))
        .On(r => r.Path.EndsWith("/games", StringComparison.Ordinal), _ => FakeHttpHandler.Json("[]"));

    /// <summary>Fake Google "gtx" endpoint: echoes the text prefixed with "[pt] " and reports English as source.</summary>
    public static FakeHttpHandler Translate() => new FakeHttpHandler()
        .On(r => r.Path.EndsWith("/translate_a/single", StringComparison.Ordinal), r =>
        {
            var q = Uri.UnescapeDataString(r.Body.StartsWith("q=", StringComparison.Ordinal) ? r.Body[2..].Replace('+', ' ') : r.Body);
            return FakeHttpHandler.Json(JsonSerializer.Serialize(new object?[] { new[] { new object?[] { "[pt] " + q, q } }, null, "en" }));
        });

    public static FakeHttpHandler Twitch() => new FakeHttpHandler()
        .On(r => r.Method == HttpMethod.Post, _ => FakeHttpHandler.Json(Fixtures.Read("igdb/twitch_token.json")));
}
