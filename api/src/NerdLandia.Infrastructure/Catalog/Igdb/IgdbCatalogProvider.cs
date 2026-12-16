using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>Games from IGDB. "Trending" = IGDB popularity primitives (see <see cref="IgdbOptions.TrendingPopularityType"/>).</summary>
internal sealed class IgdbCatalogProvider(IgdbClient client, IOptions<IgdbOptions> options, TimeProvider clock) : ICatalogProvider
{
    private readonly IgdbMapper _mapper = new(options.Value.ImageBaseUrl, clock);

    public MediaSource Source => MediaSource.Igdb;

    public IReadOnlyList<MediaType> SupportedTypes { get; } = [MediaType.Game];

    public async Task<IReadOnlyList<CatalogItemDto>> GetTrendingAsync(MediaType type, CancellationToken cancellationToken)
    {
        EnsureGame(type);
        var popularity = await client.QueryAsync<IgdbPopularity>(
            "popularity_primitives",
            IgdbQueries.Popularity(options.Value.TrendingPopularityType),
            cancellationToken);
        if (popularity.Count == 0)
        {
            return [];
        }

        var ranking = popularity
            .Select((p, index) => (p.GameId, index))
            .DistinctBy(p => p.GameId)
            .ToDictionary(p => p.GameId, p => p.index);
        var games = await client.QueryAsync<IgdbGame>("games", IgdbQueries.GamesByIds(ranking.Keys), cancellationToken);

        // IGDB returns games ordered by id; restore the popularity order.
        return [.. _mapper.ToItems(games.OrderBy(g => ranking.GetValueOrDefault(g.Id, int.MaxValue)))];
    }

    public async Task<CatalogPage> SearchAsync(string query, MediaType? type, int page, CancellationToken cancellationToken)
    {
        if (type is not null)
        {
            EnsureGame(type.Value);
        }

        if (IgdbQueries.Escape(query).Length == 0)
        {
            return CatalogPage.Empty;
        }

        var games = await client.QueryAsync<IgdbGame>("games", IgdbQueries.Search(query, page), cancellationToken);
        var hasMore = games.Count > IgdbQueries.PageSize;
        return new CatalogPage(_mapper.ToItems(games.Take(IgdbQueries.PageSize)), hasMore);
    }

    public async Task<CatalogDetailsDto?> GetDetailsAsync(MediaType type, long sourceId, CancellationToken cancellationToken)
    {
        EnsureGame(type);
        var games = await client.QueryAsync<IgdbGame>("games", IgdbQueries.Details(sourceId), cancellationToken);
        return games.Count == 0 ? null : _mapper.ToDetails(games[0]);
    }

    private static void EnsureGame(MediaType type)
    {
        if (type != MediaType.Game)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "IGDB only serves games.");
        }
    }
}
