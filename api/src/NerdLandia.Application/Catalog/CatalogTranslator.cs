using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Application.Catalog;

public interface ICatalogTranslator
{
    Task<IReadOnlyList<CatalogItemDto>> TranslateAsync(IReadOnlyList<CatalogItemDto> items, CancellationToken cancellationToken);

    Task<CatalogDetailsDto> TranslateAsync(CatalogDetailsDto details, CancellationToken cancellationToken);
}

/// <summary>
/// Translates catalog texts that are not in the target language: synopses whose <see cref="CatalogItemDto.OverviewLanguage"/>
/// differs from it (IGDB and TMDb English fallbacks) and IGDB genres. Every distinct text is translated once and cached
/// for a long time; any failure keeps the original text, so translation can never fail a request.
/// </summary>
public sealed partial class CatalogTranslator(
    ITextTranslator translator,
    HybridCache cache,
    IOptions<TranslationOptions> options,
    ILogger<CatalogTranslator> logger) : ICatalogTranslator
{
    private readonly TranslationOptions _options = options.Value;

    public async Task<IReadOnlyList<CatalogItemDto>> TranslateAsync(IReadOnlyList<CatalogItemDto> items, CancellationToken cancellationToken)
    {
        if (!_options.Enabled || items.Count == 0)
        {
            return items;
        }

        var translations = await TranslateAllAsync(items.SelectMany(TextsOf), cancellationToken);
        return [.. items.Select(i => Apply(i, translations))];
    }

    public async Task<CatalogDetailsDto> TranslateAsync(CatalogDetailsDto details, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return details;
        }

        var translations = await TranslateAllAsync(TextsOf(details).Concat(details.Similar.SelectMany(TextsOf)), cancellationToken);
        return Apply(details, translations) with
        {
            Similar = [.. details.Similar.Select(s => Apply(s, translations))],
        };
    }

    internal static string CacheKey(string text, string language)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        return $"translate:{language}:{hash}";
    }

    private IEnumerable<string> TextsOf(CatalogItemDto item)
    {
        if (item.Overview is not null && NeedsTranslation(item.OverviewLanguage))
        {
            yield return item.Overview;
        }

        if (item.Source == MediaSource.Igdb)
        {
            foreach (var genre in item.Genres.Where(g => !GameGenres.IsLocalized(g)))
            {
                yield return genre;
            }
        }
    }

    private T Apply<T>(T item, IReadOnlyDictionary<string, string?> translations)
        where T : CatalogItemDto
    {
        var result = item;
        if (item.Overview is not null && translations.TryGetValue(item.Overview, out var overview) && overview is not null)
        {
            result = result with { Overview = overview, OverviewLanguage = _options.TargetLanguage };
        }

        if (item.Source == MediaSource.Igdb && item.Genres.Count > 0)
        {
            result = result with
            {
                Genres = [.. item.Genres.Select(g => translations.GetValueOrDefault(g) ?? g).Distinct(StringComparer.OrdinalIgnoreCase)],
            };
        }

        return result;
    }

    /// <returns>Original text mapped to its translation, or to null when it could not be translated.</returns>
    private async Task<IReadOnlyDictionary<string, string?>> TranslateAllAsync(IEnumerable<string> texts, CancellationToken cancellationToken)
    {
        var distinct = texts.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal).ToList();
        var results = await Task.WhenAll(distinct.Select(async t => (Text: t, Translation: await TranslateOneAsync(t, cancellationToken))));
        return results.ToDictionary(r => r.Text, r => r.Translation, StringComparer.Ordinal);
    }

    private async Task<string?> TranslateOneAsync(string text, CancellationToken cancellationToken)
    {
        var language = _options.TargetLanguage;
        try
        {
            return await cache.GetOrCreateAsync(
                CacheKey(text, language),
                (translator, text, language),
                static async (state, ct) =>
                {
                    var translated = await state.translator.TranslateAsync(state.text, state.language, ct);
                    return SameLanguage(translated.DetectedLanguage, state.language) || string.IsNullOrWhiteSpace(translated.Text)
                        ? state.text
                        : translated.Text;
                },
                new HybridCacheEntryOptions { Expiration = _options.CacheDuration, LocalCacheExpiration = _options.CacheDuration },
                cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogTranslationFailed(ex.GetType().Name, text.Length);
            return null;
        }
    }

    private bool NeedsTranslation(string? language) =>
        language is not null && !SameLanguage(language, _options.TargetLanguage);

    private static bool SameLanguage(string? a, string b) =>
        a is not null && string.Equals(a.Split('-')[0], b.Split('-')[0], StringComparison.OrdinalIgnoreCase);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Translation failed ({Error}) for a text of {Length} chars; keeping the original")]
    private partial void LogTranslationFailed(string error, int length);
}
