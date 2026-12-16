using NerdLandia.Domain.Catalog;

namespace NerdLandia.Domain.Lists;

/// <summary>Catalog data copied into a list item at the moment it is added.</summary>
public sealed record CatalogSnapshot(
    CatalogId CatalogId,
    string Title,
    string? PosterUrl,
    string? BackdropUrl,
    int? ReleaseYear,
    IReadOnlyList<string> Genres);
