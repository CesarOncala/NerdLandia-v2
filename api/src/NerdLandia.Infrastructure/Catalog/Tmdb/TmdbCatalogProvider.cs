using System.Globalization;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Infrastructure.Catalog.Tmdb;

/// <summary>Movies and series from TMDb (pt-BR, with en-US fallback for missing synopses).</summary>
internal sealed class TmdbCatalogProvider(TmdbClient client, HybridCache cache, IOptions<TmdbOptions> options) : ICatalogProvider
{
    private const int PageSize = 20;
    private static readonly HybridCacheEntryOptions GenreCache = new() { Expiration = TimeSpan.FromHours(24), LocalCacheExpiration = TimeSpan.FromHours(24) };

    private readonly TmdbMapper _mapper = new(options.Value.ImageBaseUrl);
    private readonly TmdbOptions _options = options.Value;

    public MediaSource Source => MediaSource.Tmdb;

    public IReadOnlyList<MediaType> SupportedTypes { get; } = [MediaType.Movie, MediaType.Tv];

    public async Task<IReadOnlyList<CatalogItemDto>> GetTrendingAsync(MediaType type, CancellationToken cancellationToken)
    {
        var path = $"trending/{PathSegment(type)}/week";
        var page = await client.GetAsync<TmdbPage<TmdbListResult>>(path, Query(_options.Language), cancellationToken);
        var genres = await GetGenresAsync(type, cancellationToken);
        var items = _mapper.ToItems(page?.Results, type, genres).Take(PageSize).ToList();
        return await FillMissingOverviewsAsync(items, path, Query(_options.FallbackLanguage), type, cancellationToken);
    }

    public async Task<CatalogPage> SearchAsync(string query, MediaType? type, int page, CancellationToken cancellationToken)
    {
        var path = type is null ? "search/multi" : $"search/{PathSegment(type.Value)}";
        var parameters = new Dictionary<string, string?>
        {
            ["query"] = query,
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
            ["include_adult"] = "false",
            ["language"] = _options.Language,
        };

        var result = await client.GetAsync<TmdbPage<TmdbListResult>>(path, parameters, cancellationToken);
        if (result is null)
        {
            return CatalogPage.Empty;
        }

        var movieGenres = await GetGenresAsync(MediaType.Movie, cancellationToken);
        var tvGenres = await GetGenresAsync(MediaType.Tv, cancellationToken);
        var items = (result.Results ?? [])
            .Select(r => _mapper.ToItem(r, type, ResolveGenres(r.MediaType, type) == MediaType.Tv ? tvGenres : movieGenres))
            .OfType<CatalogItemDto>()
            .ToList();

        return new CatalogPage(items, result.Page < result.TotalPages);
    }

    public async Task<CatalogDetailsDto?> GetDetailsAsync(MediaType type, long sourceId, CancellationToken cancellationToken)
    {
        var path = $"{PathSegment(type)}/{sourceId.ToString(CultureInfo.InvariantCulture)}";
        var parameters = new Dictionary<string, string?>
        {
            ["language"] = _options.Language,
            ["append_to_response"] = "videos,images,similar,recommendations,external_ids",
            ["include_image_language"] = "pt,en,null",
            ["include_video_language"] = "pt,en,null",
        };

        var details = await client.GetAsync<TmdbDetails>(path, parameters, cancellationToken);
        if (details is null)
        {
            return null;
        }

        TmdbDetails? fallback = null;
        if (string.IsNullOrWhiteSpace(details.Overview) || string.IsNullOrWhiteSpace(details.Tagline))
        {
            fallback = await client.GetAsync<TmdbDetails>(path, Query(_options.FallbackLanguage), cancellationToken);
        }

        var genres = await GetGenresAsync(type, cancellationToken);
        return _mapper.ToDetails(details, type, genres, fallback);
    }

    private async Task<IReadOnlyList<CatalogItemDto>> FillMissingOverviewsAsync(
        List<CatalogItemDto> items,
        string path,
        IReadOnlyDictionary<string, string?> fallbackQuery,
        MediaType type,
        CancellationToken cancellationToken)
    {
        if (items.TrueForAll(i => i.Overview is not null))
        {
            return items;
        }

        // One extra request in the fallback language covers the whole page.
        var fallback = await client.GetAsync<TmdbPage<TmdbListResult>>(path, fallbackQuery, cancellationToken);
        var overviews = (fallback?.Results ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r.Overview))
            .DistinctBy(r => r.Id)
            .ToDictionary(r => r.Id, r => r.Overview!.Trim());

        return [.. items.Select(i => i.Overview is null && overviews.TryGetValue(i.SourceId, out var overview)
            ? i with { Overview = overview, OverviewLanguage = TmdbMapper.FallbackLanguage }
            : i)];
    }

    private async Task<IReadOnlyDictionary<int, string>> GetGenresAsync(MediaType type, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            $"tmdb:genres:{PathSegment(type)}:{_options.Language}",
            (client, path: $"genre/{PathSegment(type)}/list", query: Query(_options.Language)),
            static async (state, ct) =>
            {
                var list = await state.client.GetAsync<TmdbGenreList>(state.path, state.query, ct);
                return (IReadOnlyDictionary<int, string>)(list?.Genres ?? [])
                    .DistinctBy(g => g.Id)
                    .ToDictionary(g => g.Id, g => g.Name);
            },
            GenreCache,
            cancellationToken: cancellationToken);

    private static MediaType ResolveGenres(string? mediaType, MediaType? requested) =>
        mediaType == "tv" || (mediaType is null && requested == MediaType.Tv) ? MediaType.Tv : MediaType.Movie;

    private static Dictionary<string, string?> Query(string language) => new() { ["language"] = language };

    private static string PathSegment(MediaType type) => type switch
    {
        MediaType.Movie => "movie",
        MediaType.Tv => "tv",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "TMDb only serves movies and series."),
    };
}
