using FluentValidation;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;
using NerdLandia.Application.Steam;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Catalog;

public interface ICatalogService
{
    Task<TrendingResponse> GetTrendingAsync(string? type, CancellationToken cancellationToken);

    Task<PagedResponse<CatalogItemDto>> SearchAsync(SearchCatalogQuery query, CancellationToken cancellationToken);

    Task<CatalogDetailsDto> GetDetailsAsync(string type, long sourceId, CancellationToken cancellationToken);

    Task<CatalogDetailsDto> GetDetailsAsync(CatalogId id, CancellationToken cancellationToken);

    Task<CatalogSnapshot> GetSnapshotAsync(CatalogId id, CancellationToken cancellationToken);
}

/// <summary>
/// Aggregates the catalog providers, adds caching and isolates provider failures:
/// trending/search degrade to whatever the healthy providers returned, details fail with 503.
/// </summary>
public sealed partial class CatalogService(
    IEnumerable<ICatalogProvider> providers,
    HybridCache cache,
    IOptions<CatalogCacheOptions> cacheOptions,
    IValidator<SearchCatalogQuery> searchValidator,
    ICatalogTranslator translator,
    ISteamInfoService steam,
    ILogger<CatalogService> logger) : ICatalogService
{
    private readonly IReadOnlyList<ICatalogProvider> _providers = [.. providers];
    private readonly CatalogCacheOptions _cacheOptions = cacheOptions.Value;

    public async Task<TrendingResponse> GetTrendingAsync(string? type, CancellationToken cancellationToken)
    {
        if (!CatalogTypeFilter.TryParse(type, out var filter))
        {
            throw RequestValidationException.For("type", "Tipo inválido. Use all, movie, tv ou game.");
        }

        IReadOnlyList<MediaType> types = filter is { } single ? [single] : MediaTypes.All;
        var results = await Task.WhenAll(types.Select(t => TrendingForTypeAsync(t, cancellationToken)));
        return new TrendingResponse(await translator.TranslateAsync(results.Interleave(), cancellationToken));
    }

    public async Task<PagedResponse<CatalogItemDto>> SearchAsync(SearchCatalogQuery query, CancellationToken cancellationToken)
    {
        await searchValidator.ValidateAndThrowAsync(query, cancellationToken);
        _ = CatalogTypeFilter.TryParse(query.Type, out var filter);
        var text = query.Q!.Trim();
        var page = query.Page ?? 1;

        var calls = _providers
            .Where(p => filter is null || p.SupportedTypes.Contains(filter.Value))
            .Select(p => SearchProviderAsync(p, text, filter, page, cancellationToken));
        var pages = await Task.WhenAll(calls);

        return new PagedResponse<CatalogItemDto>(
            await translator.TranslateAsync(pages.Select(p => p.Items).ToList().Interleave(), cancellationToken),
            page,
            pages.Any(p => p.HasMore));
    }

    public Task<CatalogDetailsDto> GetDetailsAsync(string type, long sourceId, CancellationToken cancellationToken)
    {
        if (!MediaTypes.TryParse(type, out var mediaType))
        {
            throw RequestValidationException.For("type", "Tipo inválido. Use movie, tv ou game.");
        }

        if (sourceId <= 0)
        {
            throw RequestValidationException.For("sourceId", "O identificador deve ser um número positivo.");
        }

        return GetDetailsAsync(new CatalogId(mediaType, sourceId), cancellationToken);
    }

    public Task<CatalogDetailsDto> GetDetailsAsync(CatalogId id, CancellationToken cancellationToken) =>
        GetDetailsAsync(id, withSteam: true, cancellationToken);

    private async Task<CatalogDetailsDto> GetDetailsAsync(CatalogId id, bool withSteam, CancellationToken cancellationToken)
    {
        var provider = ProviderFor(id.Type);
        CatalogDetailsDto? details;
        try
        {
            details = await cache.GetOrCreateAsync(
                $"catalog:details:{id}",
                (provider, id),
                static (state, ct) => new ValueTask<CatalogDetailsDto?>(state.provider.GetDetailsAsync(state.id.Type, state.id.SourceId, ct)),
                Entry(_cacheOptions.Details),
                cancellationToken: cancellationToken);
        }
        catch (CatalogProviderException ex)
        {
            LogProviderFailure(ex, ex.Provider, "details", id.ToString());
            throw new CatalogUnavailableException($"O catálogo ({ex.Provider}) está indisponível no momento. Tente novamente em instantes.", ex);
        }

        if (details is null)
        {
            throw new NotFoundException($"O item '{id}' não foi encontrado no catálogo.");
        }

        // Steam first: a pt-BR store description replaces the synopsis, so the translator skips it.
        if (withSteam)
        {
            details = await steam.EnrichAsync(details, cancellationToken);
        }

        return await translator.TranslateAsync(details, cancellationToken);
    }

    public async Task<CatalogSnapshot> GetSnapshotAsync(CatalogId id, CancellationToken cancellationToken)
    {
        CatalogDetailsDto details;
        try
        {
            details = await GetDetailsAsync(id, withSteam: false, cancellationToken);
        }
        catch (NotFoundException)
        {
            throw RequestValidationException.For("catalogId", "Item não encontrado no catálogo.");
        }

        return new CatalogSnapshot(id, details.Title, details.PosterUrl, details.BackdropUrl, details.ReleaseYear, details.Genres);
    }

    private async Task<IReadOnlyList<CatalogItemDto>> TrendingForTypeAsync(MediaType type, CancellationToken cancellationToken)
    {
        var provider = ProviderFor(type);
        try
        {
            return await cache.GetOrCreateAsync(
                $"catalog:trending:{type.ToContractValue()}",
                (provider, type),
                static (state, ct) => new ValueTask<IReadOnlyList<CatalogItemDto>>(state.provider.GetTrendingAsync(state.type, ct)),
                Entry(_cacheOptions.Trending),
                cancellationToken: cancellationToken);
        }
        catch (CatalogProviderException ex)
        {
            LogProviderFailure(ex, ex.Provider, "trending", type.ToContractValue());
            return [];
        }
    }

    private async Task<CatalogPage> SearchProviderAsync(ICatalogProvider provider, string text, MediaType? type, int page, CancellationToken cancellationToken)
    {
        var typeKey = type?.ToContractValue() ?? CatalogTypeFilter.All;
        var key = $"catalog:search:{provider.Source}:{typeKey}:{page}:{text.ToUpperInvariant()}";
        try
        {
            return await cache.GetOrCreateAsync(
                key,
                (provider, text, type, page),
                static (state, ct) => new ValueTask<CatalogPage>(state.provider.SearchAsync(state.text, state.type, state.page, ct)),
                Entry(_cacheOptions.Search),
                cancellationToken: cancellationToken);
        }
        catch (CatalogProviderException ex)
        {
            LogProviderFailure(ex, ex.Provider, "search", typeKey);
            return CatalogPage.Empty;
        }
    }

    private ICatalogProvider ProviderFor(MediaType type) =>
        _providers.FirstOrDefault(p => p.SupportedTypes.Contains(type))
        ?? throw new InvalidOperationException($"No catalog provider registered for '{type}'.");

    private static HybridCacheEntryOptions Entry(TimeSpan expiration) =>
        new() { Expiration = expiration, LocalCacheExpiration = expiration };

    [LoggerMessage(Level = LogLevel.Warning, Message = "Catalog provider {Provider} failed on {Operation} ({Target})")]
    private partial void LogProviderFailure(Exception exception, string provider, string operation, string target);
}
