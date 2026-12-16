using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Common;
using NerdLandia.Application.Steam;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.UnitTests.Application;

public class CatalogServiceTests
{
    private sealed class FakeProvider(MediaSource source, params MediaType[] types) : ICatalogProvider
    {
        public bool Fail { get; set; }

        public int Calls { get; private set; }

        public CatalogDetailsDto? Details { get; set; }

        public bool HasMore { get; set; }

        public MediaSource Source => source;

        public IReadOnlyList<MediaType> SupportedTypes => types;

        public Task<IReadOnlyList<CatalogItemDto>> GetTrendingAsync(MediaType type, CancellationToken cancellationToken)
        {
            Touch();
            return Task.FromResult<IReadOnlyList<CatalogItemDto>>([Item(type, 1), Item(type, 2)]);
        }

        public Task<CatalogPage> SearchAsync(string query, MediaType? type, int page, CancellationToken cancellationToken)
        {
            Touch();
            var t = type ?? types[0];
            return Task.FromResult(new CatalogPage([Item(t, page * 10 + 1)], HasMore));
        }

        public Task<CatalogDetailsDto?> GetDetailsAsync(MediaType type, long sourceId, CancellationToken cancellationToken)
        {
            Touch();
            return Task.FromResult(Details);
        }

        private void Touch()
        {
            Calls++;
            if (Fail)
            {
                throw new CatalogProviderException(source.ToString(), "down");
            }
        }
    }

    private sealed class TaggingTranslator : ICatalogTranslator
    {
        public Task<IReadOnlyList<CatalogItemDto>> TranslateAsync(IReadOnlyList<CatalogItemDto> items, CancellationToken cancellationToken) =>
            Task.FromResult(items);

        public Task<CatalogDetailsDto> TranslateAsync(CatalogDetailsDto details, CancellationToken cancellationToken) =>
            Task.FromResult(details with { Overview = "[pt] " + details.Overview });
    }

    /// <summary>Adds a Steam block and a Portuguese overview, as the real service does for a game on Steam.</summary>
    private sealed class FakeSteam : ISteamInfoService
    {
        public int Calls { get; private set; }

        public Task<CatalogDetailsDto> EnrichAsync(CatalogDetailsDto details, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(details.Type != MediaType.Game ? details : details with
            {
                Steam = new SteamInfoDto(1, "https://store.steampowered.com/app/1/", false, null, null, 7),
                Overview = "steam",
            });
        }
    }

    private readonly FakeSteam _steam = new();

    private readonly FakeProvider _tmdb = new(MediaSource.Tmdb, MediaType.Movie, MediaType.Tv);
    private readonly FakeProvider _igdb = new(MediaSource.Igdb, MediaType.Game);

    private static CatalogItemDto Item(MediaType type, long id) => new() { SourceId = id, Type = type, Title = $"{type} {id}" };

    private CatalogService CreateService()
    {
        var cache = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();
        return new CatalogService(
            [_tmdb, _igdb],
            cache,
            Options.Create(new CatalogCacheOptions()),
            new SearchCatalogQueryValidator(),
            new TaggingTranslator(),
            _steam,
            NullLogger<CatalogService>.Instance);
    }

    [Fact]
    public async Task Trending_all_interleaves_movie_tv_and_game()
    {
        var result = await CreateService().GetTrendingAsync("all", CancellationToken.None);

        result.Items.Select(i => i.Id).ShouldBe(["movie:1", "tv:1", "game:1", "movie:2", "tv:2", "game:2"]);
    }

    [Fact]
    public async Task Trending_single_type_only_calls_that_type()
    {
        var result = await CreateService().GetTrendingAsync("game", CancellationToken.None);

        result.Items.ShouldAllBe(i => i.Type == MediaType.Game);
        _tmdb.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task Trending_returns_what_healthy_providers_gave_when_one_fails()
    {
        _igdb.Fail = true;

        var result = await CreateService().GetTrendingAsync(null, CancellationToken.None);

        result.Items.Count.ShouldBe(4);
        result.Items.ShouldAllBe(i => i.Source == MediaSource.Tmdb);
    }

    [Fact]
    public async Task Trending_rejects_unknown_type()
    {
        await Should.ThrowAsync<RequestValidationException>(() => CreateService().GetTrendingAsync("anime", CancellationToken.None));
    }

    [Fact]
    public async Task Trending_is_cached()
    {
        var service = CreateService();

        await service.GetTrendingAsync("movie", CancellationToken.None);
        await service.GetTrendingAsync("movie", CancellationToken.None);

        _tmdb.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Failures_are_not_cached()
    {
        var service = CreateService();
        _igdb.Fail = true;
        (await service.GetTrendingAsync("game", CancellationToken.None)).Items.ShouldBeEmpty();

        _igdb.Fail = false;
        (await service.GetTrendingAsync("game", CancellationToken.None)).Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Search_all_combines_providers_and_reports_has_more()
    {
        _igdb.HasMore = true;

        var result = await CreateService().SearchAsync(new SearchCatalogQuery("zelda", "all", 2), CancellationToken.None);

        result.Page.ShouldBe(2);
        result.HasMore.ShouldBeTrue();
        result.Items.Select(i => i.Id).ShouldBe(["movie:21", "game:21"]);
    }

    [Fact]
    public async Task Search_by_type_only_queries_the_matching_provider()
    {
        var result = await CreateService().SearchAsync(new SearchCatalogQuery("batman", "tv", null), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Id.ShouldBe("tv:11");
        result.Page.ShouldBe(1);
        _igdb.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task Search_degrades_when_a_provider_fails()
    {
        _tmdb.Fail = true;

        var result = await CreateService().SearchAsync(new SearchCatalogQuery("zelda", null, null), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Type.ShouldBe(MediaType.Game);
    }

    [Fact]
    public async Task Search_validates_query()
    {
        await Should.ThrowAsync<FluentValidation.ValidationException>(
            () => CreateService().SearchAsync(new SearchCatalogQuery("z", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task Details_returns_provider_result()
    {
        _tmdb.Details = new CatalogDetailsDto { SourceId = 155, Type = MediaType.Movie, Title = "Batman" };

        var details = await CreateService().GetDetailsAsync("movie", 155, CancellationToken.None);

        details.Id.ShouldBe("movie:155");
        details.Overview.ShouldBe("[pt] "); // details always go through the translator
    }

    [Fact]
    public async Task Details_not_found_throws_NotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => CreateService().GetDetailsAsync("game", 1, CancellationToken.None));
    }

    [Fact]
    public async Task Details_provider_failure_becomes_unavailable()
    {
        _tmdb.Fail = true;

        await Should.ThrowAsync<CatalogUnavailableException>(() => CreateService().GetDetailsAsync("tv", 1399, CancellationToken.None));
    }

    [Theory]
    [InlineData("anime", 1)]
    [InlineData("movie", 0)]
    public async Task Details_validates_route_values(string type, long id)
    {
        await Should.ThrowAsync<RequestValidationException>(() => CreateService().GetDetailsAsync(type, id, CancellationToken.None));
    }

    [Fact]
    public async Task Snapshot_copies_title_images_and_genres()
    {
        _igdb.Details = new CatalogDetailsDto
        {
            SourceId = 7346,
            Type = MediaType.Game,
            Title = "Zelda",
            PosterUrl = "p",
            BackdropUrl = "b",
            ReleaseYear = 2017,
            Genres = ["Adventure"],
        };

        var snapshot = await CreateService().GetSnapshotAsync(CatalogId.Parse("game:7346"), CancellationToken.None);

        snapshot.ShouldBe(new NerdLandia.Domain.Lists.CatalogSnapshot(CatalogId.Parse("game:7346"), "Zelda", "p", "b", 2017, snapshot.Genres));
        snapshot.Genres.ShouldBe(["Adventure"]);
    }

    [Fact]
    public async Task Snapshot_of_missing_entry_is_a_validation_error()
    {
        var ex = await Should.ThrowAsync<RequestValidationException>(
            () => CreateService().GetSnapshotAsync(CatalogId.Parse("movie:999"), CancellationToken.None));
        ex.Errors.Keys.ShouldContain("catalogId");
    }

    [Fact]
    public async Task Details_are_enriched_with_steam_before_translation()
    {
        _igdb.Details = new CatalogDetailsDto { SourceId = 119133, Type = MediaType.Game, Title = "Elden Ring", Overview = "english" };

        var details = await CreateService().GetDetailsAsync("game", 119133, CancellationToken.None);

        details.Steam.ShouldNotBeNull().CurrentPlayers.ShouldBe(7);
        details.Overview.ShouldBe("[pt] steam"); // the translator saw the Steam text, not the IGDB one
    }

    [Fact]
    public async Task Snapshot_does_not_call_steam()
    {
        _igdb.Details = new CatalogDetailsDto { SourceId = 119133, Type = MediaType.Game, Title = "Elden Ring" };

        await CreateService().GetSnapshotAsync(CatalogId.Parse("game:119133"), CancellationToken.None);

        _steam.Calls.ShouldBe(0);
    }
}
