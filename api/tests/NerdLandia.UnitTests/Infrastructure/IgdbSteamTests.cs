using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

/// <summary>How the IGDB side carries Steam app ids (details) and maps libraries (import).</summary>
public class IgdbSteamTests
{
    private readonly IgdbMapper _mapper = new("https://images.igdb.com/igdb/image/upload/", new FakeTimeProvider(DateTimeOffset.UtcNow));

    private static IgdbGame EldenRing() =>
        JsonSerializer.Deserialize<List<IgdbGame>>(Fixtures.Read("igdb/game_119133.json"), IgdbClient.Json)![0];

    [Fact]
    public void Details_query_asks_for_external_games()
    {
        IgdbQueries.Details(1).ShouldContain("external_games.uid,external_games.external_game_source");
    }

    [Fact]
    public void Steam_app_id_comes_from_external_games()
    {
        IgdbMapper.SteamAppId(EldenRing()).ShouldBe(1245620);
    }

    [Fact]
    public void Steam_app_id_falls_back_to_the_store_website()
    {
        var game = new IgdbGame { Id = 1, Name = "x", Websites = [new IgdbWebsite("https://store.steampowered.com/app/413150/Stardew_Valley/", 13)] };

        IgdbMapper.SteamAppId(game).ShouldBe(413150);
        IgdbMapper.SteamAppId(new IgdbGame { Id = 1, Name = "x" }).ShouldBeNull();
        IgdbMapper.SteamAppId(new IgdbGame { Id = 1, Name = "x", ExternalGames = [new IgdbExternalGame("abc", 1), new IgdbExternalGame("5", 5)] }).ShouldBeNull();
    }

    [Fact]
    public void Details_expose_exactly_one_steam_store_link()
    {
        var details = _mapper.ToDetails(EldenRing())!;

        details.Websites.Where(w => SteamText.AppIdFromStoreUrl(w.Url) is not null)
            .ShouldHaveSingleItem().ShouldBe(new WebsiteDto("Steam", "https://store.steampowered.com/app/1245620"));
    }

    [Fact]
    public void Missing_steam_link_is_added_and_links_to_other_apps_are_dropped()
    {
        IReadOnlyList<WebsiteDto> websites =
        [
            new("Site oficial", "https://example.com"),
            new("Steam", "https://store.steampowered.com/app/999/Soundtrack/"),
        ];

        IgdbMapper.WithSteamStore(websites, 1245620).ShouldBe(
        [
            new WebsiteDto("Site oficial", "https://example.com"),
            new WebsiteDto("Steam", "https://store.steampowered.com/app/1245620/"),
        ]);
        IgdbMapper.WithSteamStore(websites, null).ShouldBeSameAs(websites);
    }

    [Fact]
    public void Steam_lookup_query_filters_by_source_and_quoted_uids()
    {
        IgdbQueries.BySteamAppIds([570, 1245620]).ShouldBe(
            "fields uid,game.name,game.cover.image_id,game.artworks.image_id,game.screenshots.image_id,game.first_release_date,game.total_rating,game.genres.name; "
            + "where external_game_source = 1 & uid = (\"570\",\"1245620\"); limit 500;");
    }

    [Fact]
    public async Task Lookup_batches_ids_and_returns_items_without_synopsis()
    {
        var http = new FakeHttpHandler().On(r => r.Path.EndsWith("/external_games", StringComparison.Ordinal), SteamBackends.IgdbExternalGames);
        var igdbOptions = Options.Create(new IgdbOptions { ClientId = "id", ClientSecret = "secret" });
        var lookup = new IgdbSteamLookup(
            new IgdbClient(new HttpClient(http) { BaseAddress = new Uri(igdbOptions.Value.BaseUrl) }),
            igdbOptions,
            Options.Create(new SteamOptions { ImportBatchSize = 2, ImportBatchDelay = TimeSpan.Zero }),
            TimeProvider.System);

        var result = await lookup.FindBySteamAppIdsAsync([1245620, 367520, 413150, 570, 999999999, 570], CancellationToken.None);

        http.Requests.Count.ShouldBe(3); // 5 distinct ids in batches of 2
        result.Keys.Order().ShouldBe([570L, 367520L, 413150L, 1245620L]);
        result[1245620].Id.ShouldBe("game:119133");
        result[1245620].Title.ShouldBe("Elden Ring");
        result[1245620].PosterUrl.ShouldNotBeNull();
        result[1245620].Genres.ShouldNotBeEmpty();
        result.Values.ShouldAllBe(i => i.Overview == null && i.OverviewLanguage == null);
    }
}
