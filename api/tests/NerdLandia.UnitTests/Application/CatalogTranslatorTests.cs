using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.UnitTests.Application;

public class CatalogTranslatorTests
{
    private sealed class FakeTranslator : ITextTranslator
    {
        public List<string> Calls { get; } = [];

        public Exception? Failure { get; set; }

        public string? DetectedLanguage { get; set; } = "en";

        public Task<TranslatedText> TranslateAsync(string text, string targetLanguage, CancellationToken cancellationToken)
        {
            lock (Calls)
            {
                Calls.Add(text);
            }

            return Failure is not null
                ? Task.FromException<TranslatedText>(Failure)
                : Task.FromResult(new TranslatedText($"[{targetLanguage}] {text}", DetectedLanguage));
        }
    }

    private readonly FakeTranslator _translator = new();
    private readonly HybridCache _cache = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();

    private CatalogTranslator Create(bool enabled = true) => new(
        _translator,
        _cache,
        Options.Create(new TranslationOptions { Enabled = enabled }),
        NullLogger<CatalogTranslator>.Instance);

    private static CatalogItemDto Game(long id, string? overview, params string[] genres) => new()
    {
        SourceId = id,
        Type = MediaType.Game,
        Title = $"Game {id}",
        Overview = overview,
        OverviewLanguage = overview is null ? null : "en",
        Genres = genres,
    };

    private static CatalogItemDto Movie(long id, string overview, string language) => new()
    {
        SourceId = id,
        Type = MediaType.Movie,
        Title = $"Movie {id}",
        Overview = overview,
        OverviewLanguage = language,
        Genres = ["Ação"],
    };

    [Fact]
    public async Task Translates_igdb_overview_and_genres()
    {
        var result = await Create().TranslateAsync([Game(1, "An adventure.", "Adventure", "Puzzle")], CancellationToken.None);

        var game = result.ShouldHaveSingleItem();
        game.Overview.ShouldBe("[pt] An adventure.");
        game.OverviewLanguage.ShouldBe("pt");
        game.Genres.ShouldBe(["[pt] Adventure", "[pt] Puzzle"]);
    }

    [Fact]
    public async Task Genres_already_localized_by_the_table_are_not_sent_to_the_translator()
    {
        var game = (await Create().TranslateAsync([Game(1, null, "Aventura", "Battle royale")], CancellationToken.None)).Single();

        game.Genres.ShouldBe(["Aventura", "[pt] Battle royale"]);
        _translator.Calls.ShouldBe(["Battle royale"]);
    }

    [Fact]
    public async Task Leaves_portuguese_tmdb_texts_alone_and_translates_english_fallbacks()
    {
        var result = await Create().TranslateAsync(
            [Movie(1, "Já está em português.", "pt"), Movie(2, "Only in English.", "en")],
            CancellationToken.None);

        result[0].Overview.ShouldBe("Já está em português.");
        result[1].Overview.ShouldBe("[pt] Only in English.");
        result[1].OverviewLanguage.ShouldBe("pt");
        result.ShouldAllBe(m => m.Genres.Single() == "Ação");
        _translator.Calls.ShouldBe(["Only in English."]);
    }

    [Fact]
    public async Task Each_distinct_text_is_translated_once_and_then_cached()
    {
        var translator = Create();

        await translator.TranslateAsync([Game(1, "Same text.", "Adventure"), Game(2, "Same text.", "Adventure")], CancellationToken.None);
        await translator.TranslateAsync([Game(3, "Same text.", "Adventure")], CancellationToken.None);

        _translator.Calls.Count(c => c == "Same text.").ShouldBe(1);
        _translator.Calls.Count(c => c == "Adventure").ShouldBe(1);
    }

    [Fact]
    public async Task Disabled_translation_makes_no_calls()
    {
        var items = new[] { Game(1, "Text.", "Adventure") };

        (await Create(enabled: false).TranslateAsync(items, CancellationToken.None)).ShouldBeSameAs(items);
        _translator.Calls.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Failures_keep_the_original_text(Exception failure)
    {
        _translator.Failure = failure;

        var game = (await Create().TranslateAsync([Game(1, "Keep me.", "Adventure")], CancellationToken.None)).Single();

        game.Overview.ShouldBe("Keep me.");
        game.OverviewLanguage.ShouldBe("en");
        game.Genres.ShouldBe(["Adventure"]);
    }

    public static TheoryData<Exception> Failures() => new()
    {
        new HttpRequestException("429 Too Many Requests"),
        new TaskCanceledException("timeout"),
        new System.Text.Json.JsonException("malformed"),
    };

    [Fact]
    public async Task Failures_are_not_cached()
    {
        var translator = Create();
        _translator.Failure = new HttpRequestException("down");
        await translator.TranslateAsync([Game(1, "Retry later.")], CancellationToken.None);

        _translator.Failure = null;
        var game = (await translator.TranslateAsync([Game(1, "Retry later.")], CancellationToken.None)).Single();

        game.Overview.ShouldBe("[pt] Retry later.");
    }

    [Fact]
    public async Task Text_detected_as_target_language_is_kept()
    {
        _translator.DetectedLanguage = "pt";

        var game = (await Create().TranslateAsync([Game(1, "Um jogo.")], CancellationToken.None)).Single();

        game.Overview.ShouldBe("Um jogo.");
    }

    [Fact]
    public async Task Caller_cancellation_is_propagated()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => Create().TranslateAsync([Game(1, "Text.")], cts.Token));
    }

    [Fact]
    public async Task Details_translate_similar_items_too()
    {
        var details = new CatalogDetailsDto
        {
            SourceId = 7346,
            Type = MediaType.Game,
            Title = "Zelda",
            Overview = "Open world.",
            OverviewLanguage = "en",
            Genres = ["Adventure"],
            Similar = [Game(2, "Sequel.", "Adventure")],
        };

        var translated = await Create().TranslateAsync(details, CancellationToken.None);

        translated.Overview.ShouldBe("[pt] Open world.");
        translated.Genres.ShouldBe(["[pt] Adventure"]);
        translated.Similar.Single().Overview.ShouldBe("[pt] Sequel.");
        translated.Title.ShouldBe("Zelda");
    }

    [Fact]
    public void Cache_key_depends_on_text_and_language()
    {
        CatalogTranslator.CacheKey("abc", "pt").ShouldStartWith("translate:pt:");
        CatalogTranslator.CacheKey("abc", "pt").ShouldNotBe(CatalogTranslator.CacheKey("abd", "pt"));
        CatalogTranslator.CacheKey("abc", "pt").ShouldNotBe(CatalogTranslator.CacheKey("abc", "es"));
    }
}
