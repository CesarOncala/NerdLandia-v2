using System.Net;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Catalog;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Infrastructure.Catalog.Tmdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class CatalogProviderTests
{
    private static HybridCache NewCache() =>
        new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();

    private static TmdbCatalogProvider Tmdb(FakeHttpHandler http)
    {
        var options = Options.Create(new TmdbOptions { ApiKey = "test-key" });
        var client = new TmdbClient(new HttpClient(http) { BaseAddress = new Uri(options.Value.BaseUrl) }, options);
        return new TmdbCatalogProvider(client, NewCache(), options);
    }

    private static IgdbCatalogProvider Igdb(FakeHttpHandler http)
    {
        var options = Options.Create(new IgdbOptions { ClientId = "id", ClientSecret = "secret" });
        var client = new IgdbClient(new HttpClient(http) { BaseAddress = new Uri(options.Value.BaseUrl) });
        return new IgdbCatalogProvider(client, options, new FakeTimeProvider(DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task Tmdb_trending_sends_key_and_language_and_fills_missing_overviews_in_english()
    {
        var backend = new FakeHttpHandler()
            .On(r => r.Path.EndsWith("/trending/tv/week", StringComparison.Ordinal) && r.HasQuery("language", "en-US"), _ => FakeHttpHandler.Json(Fixtures.Read("tmdb/trending_tv_en.json")))
            .OnPath("/trending/tv/week", "tmdb/trending_tv.json")
            .OnPath("/genre/tv/list", "tmdb/genre_tv.json");

        var items = await Tmdb(backend).GetTrendingAsync(MediaType.Tv, CancellationToken.None);

        items.Count.ShouldBe(6);
        items[0].Id.ShouldBe("tv:337372");
        items[0].Overview!.ShouldStartWith("Fleeing a bloody incident");
        items[0].OverviewLanguage.ShouldBe("en");
        items[1].OverviewLanguage.ShouldBe("pt");
        items[1].Overview!.ShouldNotBeNullOrWhiteSpace();
        backend.Requests.ShouldAllBe(r => r.HasQuery("api_key", "test-key"));
        backend.Requests.ShouldContain(r => r.Path.EndsWith("/trending/tv/week") && r.HasQuery("language", "pt-BR"));
    }

    [Fact]
    public async Task Tmdb_trending_skips_fallback_when_every_overview_exists()
    {
        var http = CatalogBackends.Tmdb();

        var items = await Tmdb(http).GetTrendingAsync(MediaType.Movie, CancellationToken.None);

        items.Count.ShouldBe(6);
        http.CountRequests(r => r.Path.EndsWith("/trending/movie/week") && r.HasQuery("language", "en-US")).ShouldBe(0);
    }

    [Fact]
    public async Task Tmdb_search_multi_maps_page_and_has_more()
    {
        var http = CatalogBackends.Tmdb();

        var page = await Tmdb(http).SearchAsync("batman", null, 1, CancellationToken.None);

        page.HasMore.ShouldBeTrue();
        page.Items.Count.ShouldBe(6);
        http.Requests.ShouldContain(r => r.Path.EndsWith("/search/multi") && r.HasQuery("query", "batman") && r.HasQuery("include_adult", "false"));
    }

    [Fact]
    public async Task Tmdb_search_by_type_uses_typed_endpoint()
    {
        var http = CatalogBackends.Tmdb();

        var page = await Tmdb(http).SearchAsync("batman", MediaType.Movie, 3, CancellationToken.None);

        page.Items.ShouldAllBe(i => i.Type == MediaType.Movie);
        http.Requests.ShouldContain(r => r.Path.EndsWith("/search/movie") && r.HasQuery("page", "3"));
    }

    [Fact]
    public async Task Tmdb_details_appends_videos_images_and_recommendations()
    {
        var http = CatalogBackends.Tmdb();

        var details = await Tmdb(http).GetDetailsAsync(MediaType.Movie, 155, CancellationToken.None);

        details.ShouldNotBeNull().Title.ShouldBe("Batman: O Cavaleiro das Trevas");
        var request = http.Requests.First(r => r.Path.EndsWith("/movie/155"));
        request.HasQuery("append_to_response", "videos,images,similar,recommendations,external_ids").ShouldBeTrue();
        request.HasQuery("include_video_language", "pt,en,null").ShouldBeTrue();
    }

    [Fact]
    public async Task Tmdb_details_fetches_english_when_portuguese_overview_is_empty()
    {
        var http = new FakeHttpHandler()
            .On(r => r.Path.EndsWith("/movie/155") && r.HasQuery("language", "en-US"), _ => FakeHttpHandler.Json(Fixtures.Read("tmdb/movie_155_en.json")))
            .On(r => r.Path.EndsWith("/movie/155"), _ => FakeHttpHandler.Json("""{"id":155,"title":"Batman: O Cavaleiro das Trevas","overview":"","tagline":""}"""))
            .OnPath("/genre/movie/list", "tmdb/genre_movie.json");

        var details = await Tmdb(http).GetDetailsAsync(MediaType.Movie, 155, CancellationToken.None);

        details!.Overview!.ShouldStartWith("Batman raises the stakes");
        details.Tagline.ShouldBe("Welcome to a world without rules.");
    }

    [Fact]
    public async Task Tmdb_details_returns_null_on_404()
    {
        (await Tmdb(CatalogBackends.Tmdb()).GetDetailsAsync(MediaType.Movie, 999, CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Tmdb_server_errors_and_outages_become_provider_exceptions()
    {
        var failing = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("{}", HttpStatusCode.InternalServerError));
        (await Should.ThrowAsync<CatalogProviderException>(() => Tmdb(failing).GetTrendingAsync(MediaType.Movie, CancellationToken.None)))
            .Provider.ShouldBe("TMDb");

        var down = CatalogBackends.Tmdb();
        down.Down = true;
        await Should.ThrowAsync<CatalogProviderException>(() => Tmdb(down).GetDetailsAsync(MediaType.Tv, 1399, CancellationToken.None));

        var garbage = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("<html>"));
        await Should.ThrowAsync<CatalogProviderException>(() => Tmdb(garbage).GetDetailsAsync(MediaType.Tv, 1399, CancellationToken.None));
    }

    [Fact]
    public async Task Tmdb_does_not_serve_games()
    {
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => Tmdb(CatalogBackends.Tmdb()).GetTrendingAsync(MediaType.Game, CancellationToken.None));
    }

    [Fact]
    public void Tmdb_url_builder_escapes_values_and_appends_key()
    {
        TmdbClient.BuildUrl("/search/multi", new Dictionary<string, string?> { ["query"] = "o senhor & os anéis", ["skip"] = null }, "k")
            .ShouldBe("search/multi?query=o%20senhor%20%26%20os%20an%C3%A9is&api_key=k");
    }

    [Fact]
    public async Task Igdb_trending_keeps_popularity_order()
    {
        var http = CatalogBackends.Igdb();

        var items = await Igdb(http).GetTrendingAsync(MediaType.Game, CancellationToken.None);

        items.Select(i => i.SourceId).ShouldBe([17269L, 1020, 135400, 1905, 25076, 121]);
        http.Requests.First().Body.ShouldContain("where popularity_type = 3;");
        http.Requests.Last().Body.ShouldContain("where id = (17269,1020,135400,1905,25076,121);");
    }

    [Fact]
    public async Task Igdb_trending_with_no_popularity_data_is_empty()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("[]"));

        (await Igdb(http).GetTrendingAsync(MediaType.Game, CancellationToken.None)).ShouldBeEmpty();
        http.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Igdb_search_pages_with_offset_and_detects_more_results()
    {
        var many = "[" + string.Join(',', Enumerable.Range(1, 21).Select(i => $$"""{"id":{{i}},"name":"Game {{i}}"}""")) + "]";
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json(many));

        var page = await Igdb(http).SearchAsync("zelda", MediaType.Game, 2, CancellationToken.None);

        page.HasMore.ShouldBeTrue();
        page.Items.Count.ShouldBe(20);
        http.Requests.Single().Body.ShouldBe(
            $"search \"zelda\"; fields {IgdbQueries.ItemFields}; where game_type = (0,4,8,9,10,11); limit 21; offset 20;");
    }

    [Fact]
    public async Task Igdb_search_fixture_has_no_more_pages()
    {
        var page = await Igdb(CatalogBackends.Igdb()).SearchAsync("zelda", null, 1, CancellationToken.None);

        page.HasMore.ShouldBeFalse();
        page.Items.Count.ShouldBe(7);
    }

    [Fact]
    public async Task Igdb_search_with_only_unsafe_characters_skips_the_request()
    {
        var http = CatalogBackends.Igdb();

        (await Igdb(http).SearchAsync("\"\";", null, 1, CancellationToken.None)).Items.ShouldBeEmpty();
        http.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Igdb_details_and_not_found()
    {
        var provider = Igdb(CatalogBackends.Igdb());

        (await provider.GetDetailsAsync(MediaType.Game, 7346, CancellationToken.None))!.Title.ShouldBe("The Legend of Zelda: Breath of the Wild");
        (await provider.GetDetailsAsync(MediaType.Game, 1, CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Igdb_errors_become_provider_exceptions()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("""{"title":"Syntax Error"}""", HttpStatusCode.BadRequest));

        (await Should.ThrowAsync<CatalogProviderException>(() => Igdb(http).GetDetailsAsync(MediaType.Game, 1, CancellationToken.None)))
            .Provider.ShouldBe("IGDB");
    }

    [Theory]
    [InlineData("zelda", "zelda")]
    [InlineData("  \"zelda\"; fields *  ", "zelda fields *")]
    [InlineData("a\\b", "ab")]
    public void Igdb_search_text_is_escaped(string input, string expected)
    {
        IgdbQueries.Escape(input).ShouldBe(expected);
    }
}
