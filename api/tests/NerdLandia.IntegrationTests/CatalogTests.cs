using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

public class CatalogTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Api.CreateClient();

    private static IEnumerable<string> Ids(JsonNode body) =>
        body["items"]!.AsArray().Select(i => i!["id"]!.GetValue<string>());

    [Fact]
    public async Task Trending_all_interleaves_movies_series_and_games()
    {
        var body = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=all"))!;

        var items = body["items"]!.AsArray();
        items.Count.ShouldBe(18);
        items.Take(3).Select(i => i!["type"]!.GetValue<string>()).ShouldBe(["movie", "tv", "game"]);
        var first = items[0]!;
        first["id"]!.GetValue<string>().ShouldBe("movie:1003596");
        first["source"]!.GetValue<string>().ShouldBe("tmdb");
        first["sourceId"]!.GetValue<long>().ShouldBe(1003596);
        first["posterUrl"]!.GetValue<string>().ShouldStartWith("https://image.tmdb.org/t/p/w500/");
        first["backdropUrl"]!.GetValue<string>().ShouldStartWith("https://image.tmdb.org/t/p/w1280/");
        first["genres"]!.AsArray().Count.ShouldBeGreaterThan(0);
        items[2]!["source"]!.GetValue<string>().ShouldBe("igdb");
        items[2]!["posterUrl"]!.GetValue<string>().ShouldStartWith("https://images.igdb.com/igdb/image/upload/t_cover_big/");
    }

    [Fact]
    public async Task Trending_default_type_is_all_and_type_filter_works()
    {
        var all = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/trending"))!;
        var games = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=game"))!;

        Ids(all).Count().ShouldBe(18);
        Ids(games).ShouldBe(["game:17269", "game:1020", "game:135400", "game:1905", "game:25076", "game:121"]);
    }

    [Fact]
    public async Task Trending_rejects_unknown_type()
    {
        using var response = await _client.GetAsync("/api/catalog/trending?type=anime");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.JsonAsync())["errors"]!["type"].ShouldNotBeNull();
    }

    [Fact]
    public async Task Search_all_returns_tmdb_and_igdb_results()
    {
        var body = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/search?q=batman&type=all&page=1"))!;

        body["page"]!.GetValue<int>().ShouldBe(1);
        body["hasMore"]!.GetValue<bool>().ShouldBeTrue();
        var ids = Ids(body).ToList();
        ids.ShouldContain("tv:2287");
        ids.ShouldContain("movie:414906");
        ids.ShouldContain("game:1022");
        ids.ShouldNotContain(id => id.EndsWith(":3894", StringComparison.Ordinal)); // person result is dropped
    }

    [Fact]
    public async Task Search_by_type_only_returns_that_type()
    {
        var body = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/search?q=zelda&type=game"))!;

        body["items"]!.AsArray().ShouldAllBe(i => i!["type"]!.GetValue<string>() == "game");
        body["hasMore"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Theory]
    [InlineData("/api/catalog/search?q=b")]
    [InlineData("/api/catalog/search")]
    [InlineData("/api/catalog/search?q=batman&type=book")]
    [InlineData("/api/catalog/search?q=batman&page=0")]
    public async Task Search_validation(string url)
    {
        using var response = await _client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Movie_details_include_images_companies_trailers_and_similar()
    {
        var details = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/movie/155"))!;

        details["id"]!.GetValue<string>().ShouldBe("movie:155");
        details["title"]!.GetValue<string>().ShouldBe("Batman: O Cavaleiro das Trevas");
        details["overview"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace();
        details["tagline"]!.GetValue<string>().ShouldBe("Bem-vindo ao mundo sem regras.");
        details["releaseDate"]!.GetValue<string>().ShouldBe("2008-07-16");
        details["runtimeMinutes"]!.GetValue<int>().ShouldBe(152);
        details["rating"]!.GetValue<double>().ShouldBe(8.5);
        details["companies"]![0]!["role"]!.GetValue<string>().ShouldBe("production");
        details["companies"]![0]!["logoUrl"]!.GetValue<string>().ShouldStartWith("https://image.tmdb.org/t/p/w185/");
        details["trailers"]![0]!["url"]!.GetValue<string>().ShouldStartWith("https://www.youtube.com/watch?v=");
        details["images"]!["backdrops"]!.AsArray().Count.ShouldBe(12);
        details["images"]!["posters"]!.AsArray().Count.ShouldBe(12);
        details["images"]!["screenshots"]!.AsArray().ShouldBeEmpty();
        details["platforms"]!.AsArray().ShouldBeEmpty();
        details["websites"]!.AsArray().ShouldContain(w => w!["label"]!.GetValue<string>() == "IMDb");
        details["similar"]!.AsArray().Count.ShouldBe(4);
        details["seasons"].ShouldBeNull();
    }

    [Fact]
    public async Task Tv_details_include_seasons_and_episodes()
    {
        var details = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/tv/1399"))!;

        details["type"]!.GetValue<string>().ShouldBe("tv");
        details["seasons"]!.GetValue<int>().ShouldBe(8);
        details["episodes"]!.GetValue<int>().ShouldBe(73);
        details["status"]!.GetValue<string>().ShouldBe("Ended");
    }

    [Fact]
    public async Task Game_details_include_platforms_developers_and_publishers()
    {
        var details = (await _client.GetFromJsonAsync<JsonObject>("/api/catalog/game/7346"))!;

        details["source"]!.GetValue<string>().ShouldBe("igdb");
        details["platforms"]!.AsArray().Select(p => p!.GetValue<string>()).ShouldBe(["Wii U", "Nintendo Switch"]);
        details["companies"]!.AsArray().Select(c => c!["role"]!.GetValue<string>()).ShouldBe(["developer", "publisher"]);
        details["images"]!["screenshots"]!.AsArray().Count.ShouldBe(9);
        details["backdropUrl"]!.GetValue<string>().ShouldStartWith("https://images.igdb.com/igdb/image/upload/t_1080p/");
        details["trailers"]!.AsArray().Count.ShouldBeGreaterThan(0);
        details["similar"]!.AsArray().Count.ShouldBe(4);
    }

    [Theory]
    [InlineData("/api/catalog/movie/999")]
    [InlineData("/api/catalog/game/1")]
    public async Task Unknown_entries_return_404(string url)
    {
        using var response = await _client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Unknown_type_in_details_returns_400()
    {
        (await _client.GetAsync("/api/catalog/anime/1")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Details_are_cached()
    {
        var factory = fixture.CreateFactory();
        var client = factory.CreateClient();

        await client.GetAsync("/api/catalog/tv/1399");
        await client.GetAsync("/api/catalog/tv/1399");

        factory.Tmdb.CountRequests(r => r.Path.EndsWith("/tv/1399", StringComparison.Ordinal)).ShouldBe(1);
    }
}
