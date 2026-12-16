using NerdLandia.Application.Users;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Application;

public class StatsCalculatorTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static ListItem Item(UserList list, string id, ListItemStatus status, int? rating, int minutes, params string[] genres)
    {
        var item = list.AddItem(new CatalogSnapshot(CatalogId.Parse(id), id, null, null, null, genres), status, T0);
        item.Rate(rating, T0.AddMinutes(minutes));
        return item;
    }

    [Fact]
    public void Empty_input_returns_zeroes_with_every_key()
    {
        var stats = StatsCalculator.Calculate([]);

        stats.TotalItems.ShouldBe(0);
        stats.ByStatus.Keys.ShouldBe(["planned", "inProgress", "completed", "onHold", "dropped"], ignoreOrder: true);
        stats.ByStatus.Values.ShouldAllBe(v => v == 0);
        stats.ByType.Keys.ShouldBe(["movie", "tv", "game"], ignoreOrder: true);
        stats.TopGenres.ShouldBeEmpty();
        stats.AverageRating.ShouldBeNull();
        stats.RecentlyUpdated.ShouldBeEmpty();
    }

    [Fact]
    public void Counts_by_status_type_genre_and_average_rating()
    {
        var list = UserList.CreateFavorites(Guid.NewGuid(), T0);
        var items = new[]
        {
            Item(list, "movie:1", ListItemStatus.Completed, 5, 1, "Ação", "Crime"),
            Item(list, "movie:2", ListItemStatus.Planned, 4, 2, "Ação"),
            Item(list, "tv:1", ListItemStatus.InProgress, null, 3, "Drama", "ação"),
            Item(list, "game:1", ListItemStatus.Dropped, 4, 4, "RPG"),
        };

        var stats = StatsCalculator.Calculate(items);

        stats.TotalItems.ShouldBe(4);
        stats.ByStatus["completed"].ShouldBe(1);
        stats.ByStatus["planned"].ShouldBe(1);
        stats.ByStatus["inProgress"].ShouldBe(1);
        stats.ByStatus["dropped"].ShouldBe(1);
        stats.ByStatus["onHold"].ShouldBe(0);
        stats.ByType["movie"].ShouldBe(2);
        stats.ByType["tv"].ShouldBe(1);
        stats.ByType["game"].ShouldBe(1);
        stats.TopGenres[0].ShouldBe(new GenreCount("Ação", 3));
        stats.AverageRating.ShouldBe(4.3);
        stats.RecentlyUpdated.Select(i => i.CatalogId).ShouldBe(["game:1", "tv:1", "movie:2", "movie:1"]);
    }

    [Fact]
    public void Same_title_in_two_lists_counts_once_using_latest_entry()
    {
        var favorites = UserList.CreateFavorites(Guid.NewGuid(), T0);
        var custom = UserList.CreateCustom(favorites.OwnerId, "Outra", null, 1, T0);
        var older = Item(favorites, "movie:1", ListItemStatus.Planned, 2, 1);
        var newer = Item(custom, "movie:1", ListItemStatus.Completed, 5, 10);

        var stats = StatsCalculator.Calculate([older, newer]);

        stats.TotalItems.ShouldBe(1);
        stats.ByStatus["completed"].ShouldBe(1);
        stats.ByStatus["planned"].ShouldBe(0);
        stats.AverageRating.ShouldBe(5);
    }

    [Fact]
    public void Limits_top_genres_to_8_and_recently_updated_to_6()
    {
        var list = UserList.CreateFavorites(Guid.NewGuid(), T0);
        var items = Enumerable.Range(1, 10)
            .Select(i => Item(list, $"game:{i}", ListItemStatus.Planned, null, i, $"G{i:00}"))
            .ToList();

        var stats = StatsCalculator.Calculate(items);

        stats.TopGenres.Count.ShouldBe(StatsCalculator.MaxTopGenres);
        stats.TopGenres.Select(g => g.Name).ShouldBe(["G01", "G02", "G03", "G04", "G05", "G06", "G07", "G08"]);
        stats.RecentlyUpdated.Count.ShouldBe(StatsCalculator.MaxRecentlyUpdated);
        stats.RecentlyUpdated[0].CatalogId.ShouldBe("game:10");
    }

    [Fact]
    public void Average_rating_is_rounded_to_one_decimal()
    {
        var list = UserList.CreateFavorites(Guid.NewGuid(), T0);
        var items = new[]
        {
            Item(list, "movie:1", ListItemStatus.Completed, 5, 1),
            Item(list, "movie:2", ListItemStatus.Completed, 4, 1),
            Item(list, "movie:3", ListItemStatus.Completed, 4, 1),
        };

        StatsCalculator.Calculate(items).AverageRating.ShouldBe(4.3);
    }
}
