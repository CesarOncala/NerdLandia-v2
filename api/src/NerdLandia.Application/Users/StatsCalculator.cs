using NerdLandia.Application.Lists;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Users;

/// <summary>
/// Pure statistics over a user's list items. A title present in several lists counts once
/// (its most recently updated entry wins), so "Favoritos" plus a custom list does not double-count.
/// </summary>
public static class StatsCalculator
{
    public const int MaxTopGenres = 8;
    public const int MaxRecentlyUpdated = 6;

    public static UserStatsDto Calculate(IEnumerable<ListItem> items)
    {
        var distinct = items
            .GroupBy(i => i.CatalogId)
            .Select(g => g.OrderByDescending(i => i.UpdatedAt).First())
            .ToList();

        var byStatus = Enum.GetValues<ListItemStatus>()
            .ToDictionary(s => ContractName(s), s => distinct.Count(i => i.Status == s));

        var byType = MediaTypes.All
            .ToDictionary(t => t.ToContractValue(), t => distinct.Count(i => i.Type == t));

        var topGenres = distinct
            .SelectMany(i => i.Genres.Distinct(StringComparer.OrdinalIgnoreCase))
            .GroupBy(g => g, StringComparer.OrdinalIgnoreCase)
            .Select(g => new GenreCount(g.First(), g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Name, StringComparer.Ordinal)
            .Take(MaxTopGenres)
            .ToList();

        var ratings = distinct.Where(i => i.Rating.HasValue).Select(i => i.Rating!.Value).ToList();
        double? averageRating = ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1, MidpointRounding.AwayFromZero);

        var recentlyUpdated = distinct
            .OrderByDescending(i => i.UpdatedAt)
            .Take(MaxRecentlyUpdated)
            .Select(ListItemDto.From)
            .ToList();

        return new UserStatsDto(distinct.Count, byStatus, byType, topGenres, averageRating, recentlyUpdated);
    }

    private static string ContractName(ListItemStatus status)
    {
        var name = status.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}
