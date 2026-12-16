using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Application.Abstractions;

/// <summary>
/// Port for an external catalog (TMDb for movies/series, IGDB for games).
/// Implementations throw <see cref="Common.CatalogProviderException"/> when the remote service fails.
/// </summary>
public interface ICatalogProvider
{
    MediaSource Source { get; }

    IReadOnlyList<MediaType> SupportedTypes { get; }

    Task<IReadOnlyList<CatalogItemDto>> GetTrendingAsync(MediaType type, CancellationToken cancellationToken);

    /// <param name="type">A single type, or <c>null</c> for every type this provider supports.</param>
    Task<CatalogPage> SearchAsync(string query, MediaType? type, int page, CancellationToken cancellationToken);

    /// <returns><c>null</c> when the entry does not exist.</returns>
    Task<CatalogDetailsDto?> GetDetailsAsync(MediaType type, long sourceId, CancellationToken cancellationToken);
}
