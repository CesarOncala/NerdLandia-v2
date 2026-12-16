using NerdLandia.Application.Common;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Lists;

public sealed record ListItemDto(
    Guid Id,
    string CatalogId,
    MediaType Type,
    string Title,
    string? PosterUrl,
    string? BackdropUrl,
    int? ReleaseYear,
    ListItemStatus Status,
    int? Rating,
    string? Review,
    int? Progress,
    DateTime AddedAt,
    DateTime UpdatedAt)
{
    public static ListItemDto From(ListItem item) => new(
        item.Id,
        item.CatalogId.ToString(),
        item.Type,
        item.Title,
        item.PosterUrl,
        item.BackdropUrl,
        item.ReleaseYear,
        item.Status,
        item.Rating,
        item.Review,
        item.Progress,
        item.AddedAt,
        item.UpdatedAt);
}

public record UserListSummaryDto
{
    public const int MaxCovers = 4;

    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public required ListKind Kind { get; init; }

    public required int ItemCount { get; init; }

    public IReadOnlyList<string> CoverUrls { get; init; } = [];

    public required DateTime UpdatedAt { get; init; }
}

public sealed record UserListDetailsDto : UserListSummaryDto
{
    public IReadOnlyList<ListItemDto> Items { get; init; } = [];
}

public sealed record MembershipDto(Guid ListId, string ListName, Guid ItemId, ListItemStatus Status);

public sealed record SaveListRequest(string? Name, string? Description);

public sealed record AddListItemRequest(string? CatalogId, ListItemStatus? Status);

/// <summary>Only the fields present in the JSON body are changed; an explicit <c>null</c> clears rating, review or progress.</summary>
public sealed record PatchListItemRequest
{
    public Optional<ListItemStatus?> Status { get; init; }

    public Optional<int?> Rating { get; init; }

    public Optional<string?> Review { get; init; }

    public Optional<int?> Progress { get; init; }
}
