using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.UnitTests.Application;

public class SteamInfoServiceTests
{
    private const string PortugueseText = "O NOVO RPG DE AÇÃO E FANTASIA. Levante-se, Maculado, e seja guiado pela graça.";

    private sealed class FakeStore : ISteamStore
    {
        public SteamAppDetails? App { get; set; } = new(false, new SteamPriceDto("BRL", 274.5m, 137.25m, 50), PortugueseText);

        public SteamReviewsDto? Reviews { get; set; } = new("Muito positivas", 93, 843590);

        public int? Players { get; set; } = 16490;

        public bool FailApp { get; set; }

        public bool FailReviews { get; set; }

        public bool FailPlayers { get; set; }

        public int Calls { get; private set; }

        public Task<SteamAppDetails?> GetAppDetailsAsync(long appId, CancellationToken cancellationToken) => Answer(FailApp, App);

        public Task<SteamReviewsDto?> GetReviewsAsync(long appId, CancellationToken cancellationToken) => Answer(FailReviews, Reviews);

        public Task<int?> GetCurrentPlayersAsync(long appId, CancellationToken cancellationToken) => Answer(FailPlayers, Players);

        private Task<T> Answer<T>(bool fail, T value)
        {
            Calls++;
            return fail ? Task.FromException<T>(new HttpRequestException("down")) : Task.FromResult(value);
        }
    }

    private readonly FakeStore _store = new();
    private readonly HybridCache _cache = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();

    private SteamInfoService CreateService() =>
        new(_store, _cache, Options.Create(new SteamOptions()), NullLogger<SteamInfoService>.Instance);

    private static CatalogDetailsDto Game(params WebsiteDto[] websites) => new()
    {
        SourceId = 119133,
        Type = MediaType.Game,
        Title = "Elden Ring",
        Overview = "Elden Ring is an action RPG.",
        OverviewLanguage = "en",
        Websites = websites,
    };

    private static CatalogDetailsDto EldenRing() => Game(
        new WebsiteDto("Site oficial", "https://www.bandainamcoent.com/games/elden-ring"),
        new WebsiteDto("Steam", "https://store.steampowered.com/app/1245620"));

    [Fact]
    public async Task Game_on_steam_gets_every_part_and_the_portuguese_description()
    {
        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam.ShouldBe(new SteamInfoDto(
            1245620,
            "https://store.steampowered.com/app/1245620/",
            false,
            new SteamPriceDto("BRL", 274.5m, 137.25m, 50),
            new SteamReviewsDto("Muito positivas", 93, 843590),
            16490));
        details.Overview.ShouldBe(PortugueseText);
        details.OverviewLanguage.ShouldBe("pt");
    }

    [Fact]
    public async Task English_store_description_keeps_the_original_overview()
    {
        _store.App = new SteamAppDetails(true, null, "Every day, millions of players worldwide enter battle as one of over a hundred heroes.");

        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam!.IsFree.ShouldBeTrue();
        details.Steam.Price.ShouldBeNull();
        details.Overview.ShouldBe("Elden Ring is an action RPG.");
        details.OverviewLanguage.ShouldBe("en");
    }

    [Fact]
    public async Task Movies_and_games_without_a_steam_link_are_untouched()
    {
        var movie = new CatalogDetailsDto { SourceId = 155, Type = MediaType.Movie, Title = "Batman", Websites = [new WebsiteDto("Steam", "https://store.steampowered.com/app/1/")] };
        var service = CreateService();

        (await service.EnrichAsync(movie, CancellationToken.None)).ShouldBeSameAs(movie);
        var noSteam = Game(new WebsiteDto("Site oficial", "https://example.com"));
        (await service.EnrichAsync(noSteam, CancellationToken.None)).ShouldBeSameAs(noSteam);
        _store.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task App_missing_from_the_store_means_no_steam_block()
    {
        _store.App = null;

        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam.ShouldBeNull();
        details.Overview.ShouldBe("Elden Ring is an action RPG.");
    }

    [Fact]
    public async Task Each_part_fails_independently()
    {
        _store.FailReviews = true;
        _store.FailPlayers = true;

        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam.ShouldNotBeNull();
        details.Steam.Price.ShouldNotBeNull();
        details.Steam.Reviews.ShouldBeNull();
        details.Steam.CurrentPlayers.ShouldBeNull();
    }

    [Fact]
    public async Task Failed_store_page_keeps_reviews_and_players()
    {
        _store.FailApp = true;

        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam.ShouldNotBeNull();
        details.Steam.IsFree.ShouldBeFalse();
        details.Steam.Price.ShouldBeNull();
        details.Steam.Reviews.ShouldNotBeNull();
        details.Overview.ShouldBe("Elden Ring is an action RPG.");
    }

    [Fact]
    public async Task Steam_down_means_no_steam_block()
    {
        _store.FailApp = _store.FailReviews = _store.FailPlayers = true;

        var details = await CreateService().EnrichAsync(EldenRing(), CancellationToken.None);

        details.Steam.ShouldBeNull();
    }

    [Fact]
    public async Task Parts_are_cached_but_failures_are_not()
    {
        _store.FailPlayers = true;
        var service = CreateService();

        await service.EnrichAsync(EldenRing(), CancellationToken.None);
        _store.FailPlayers = false;
        var second = await service.EnrichAsync(EldenRing(), CancellationToken.None);

        _store.Calls.ShouldBe(4); // 3 on the first call, only the failed players part again
        second.Steam!.CurrentPlayers.ShouldBe(16490);
    }

    [Fact]
    public void App_id_comes_from_the_first_steam_store_link()
    {
        SteamInfoService.AppIdOf(Game(
            new WebsiteDto("Site oficial", "https://example.com"),
            new WebsiteDto("Steam", "https://store.steampowered.com/app/367520/Hollow_Knight/"))).ShouldBe(367520);
        SteamInfoService.AppIdOf(Game()).ShouldBeNull();
    }
}
