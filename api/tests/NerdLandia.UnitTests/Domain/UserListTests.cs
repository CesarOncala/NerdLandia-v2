using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Common;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Domain;

public class UserListTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateTime T0 = new(2026, 12, 16, 18, 0, 0, DateTimeKind.Utc);

    internal static CatalogSnapshot Snapshot(string id = "movie:155", string title = "Batman", params string[] genres) =>
        new(CatalogId.Parse(id), title, "https://image.tmdb.org/t/p/w500/p.jpg", null, 2008, genres);

    [Fact]
    public void Favorites_list_has_fixed_name_and_kind()
    {
        var list = UserList.CreateFavorites(Owner, T0);

        list.Name.ShouldBe("Favoritos");
        list.Kind.ShouldBe(ListKind.Favorites);
        list.OwnerId.ShouldBe(Owner);
        list.UpdatedAt.ShouldBe(T0);
    }

    [Fact]
    public void Favorites_list_cannot_be_deleted()
    {
        var list = UserList.CreateFavorites(Owner, T0);

        var ex = Should.Throw<DomainConflictException>(list.EnsureCanBeDeleted);
        ex.Code.ShouldBe("favorites_cannot_be_deleted");
    }

    [Fact]
    public void Custom_list_can_be_deleted()
    {
        var list = UserList.CreateCustom(Owner, "Animes", null, 1, T0);

        Should.NotThrow(list.EnsureCanBeDeleted);
    }

    [Fact]
    public void Custom_list_trims_name_and_description_and_normalizes_name()
    {
        var list = UserList.CreateCustom(Owner, "  Para ver  ", "   ", 0, T0);

        list.Name.ShouldBe("Para ver");
        list.NormalizedName.ShouldBe("PARA VER");
        list.Description.ShouldBeNull();
        list.Kind.ShouldBe(ListKind.Custom);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_is_required(string name)
    {
        var ex = Should.Throw<DomainValidationException>(() => UserList.CreateCustom(Owner, name, null, 0, T0));
        ex.Field.ShouldBe("name");
    }

    [Fact]
    public void Name_has_at_most_60_characters()
    {
        Should.NotThrow(() => UserList.CreateCustom(Owner, new string('a', 60), null, 0, T0));
        Should.Throw<DomainValidationException>(() => UserList.CreateCustom(Owner, new string('a', 61), null, 0, T0));
    }

    [Fact]
    public void Description_has_at_most_280_characters()
    {
        Should.NotThrow(() => UserList.CreateCustom(Owner, "x", new string('d', 280), 0, T0));
        var ex = Should.Throw<DomainValidationException>(() => UserList.CreateCustom(Owner, "x", new string('d', 281), 0, T0));
        ex.Field.ShouldBe("description");
    }

    [Fact]
    public void Steam_library_has_steam_kind_and_can_be_deleted()
    {
        var list = UserList.CreateSteamLibrary(Owner, ListRules.SteamLibraryName, 1, T0);

        list.Name.ShouldBe("Biblioteca Steam");
        list.Kind.ShouldBe(ListKind.Steam);
        Should.NotThrow(list.EnsureCanBeDeleted);
    }

    [Fact]
    public void Steam_library_counts_towards_the_list_limit()
    {
        var ex = Should.Throw<DomainConflictException>(() => UserList.CreateSteamLibrary(Owner, ListRules.SteamLibraryName, 50, T0));
        ex.Code.ShouldBe("list_limit_reached");
    }

    [Fact]
    public void A_user_can_have_at_most_50_lists()
    {
        Should.NotThrow(() => UserList.CreateCustom(Owner, "ok", null, 49, T0));
        var ex = Should.Throw<DomainConflictException>(() => UserList.CreateCustom(Owner, "too many", null, 50, T0));
        ex.Code.ShouldBe("list_limit_reached");
    }

    [Fact]
    public void Owner_is_required()
    {
        Should.Throw<ArgumentException>(() => UserList.CreateCustom(Guid.Empty, "x", null, 0, T0));
    }

    [Fact]
    public void UpdateDetails_changes_name_and_timestamp()
    {
        var list = UserList.CreateCustom(Owner, "Old", "desc", 0, T0);

        list.UpdateDetails("New", null, T0.AddHours(1));

        list.Name.ShouldBe("New");
        list.Description.ShouldBeNull();
        list.UpdatedAt.ShouldBe(T0.AddHours(1));
    }

    [Fact]
    public void AddItem_copies_snapshot_and_defaults()
    {
        var list = UserList.CreateFavorites(Owner, T0);

        var item = list.AddItem(Snapshot(genres: ["Ação", "Crime"]), ListItemStatus.Planned, T0.AddMinutes(5));

        list.Items.ShouldHaveSingleItem().ShouldBeSameAs(item);
        item.ListId.ShouldBe(list.Id);
        item.CatalogId.ToString().ShouldBe("movie:155");
        item.Type.ShouldBe(MediaType.Movie);
        item.Title.ShouldBe("Batman");
        item.Genres.ShouldBe(["Ação", "Crime"]);
        item.Status.ShouldBe(ListItemStatus.Planned);
        item.AddedAt.ShouldBe(T0.AddMinutes(5));
        list.UpdatedAt.ShouldBe(T0.AddMinutes(5));
    }

    [Fact]
    public void AddItem_rejects_duplicates()
    {
        var list = UserList.CreateFavorites(Owner, T0);
        list.AddItem(Snapshot(), ListItemStatus.Planned, T0);

        var ex = Should.Throw<DomainConflictException>(() => list.AddItem(Snapshot(title: "Again"), ListItemStatus.Completed, T0));
        ex.Code.ShouldBe("item_already_in_list");
        list.Items.Count.ShouldBe(1);
    }

    [Fact]
    public void Same_number_with_another_type_is_not_a_duplicate()
    {
        var list = UserList.CreateFavorites(Owner, T0);
        list.AddItem(Snapshot("movie:1"), ListItemStatus.Planned, T0);

        Should.NotThrow(() => list.AddItem(Snapshot("tv:1"), ListItemStatus.Planned, T0));
    }

    [Fact]
    public void A_list_holds_at_most_1000_items()
    {
        var list = UserList.CreateFavorites(Owner, T0);
        for (var i = 1; i <= ListRules.MaxItemsPerList; i++)
        {
            list.AddItem(Snapshot($"game:{i}"), ListItemStatus.Planned, T0);
        }

        var ex = Should.Throw<DomainConflictException>(() => list.AddItem(Snapshot("game:5000"), ListItemStatus.Planned, T0));
        ex.Code.ShouldBe("item_limit_reached");
    }

    [Fact]
    public void RemoveItem_removes_and_touches_the_list()
    {
        var list = UserList.CreateFavorites(Owner, T0);
        var item = list.AddItem(Snapshot(), ListItemStatus.Planned, T0);

        list.RemoveItem(item.Id, T0.AddDays(1)).ShouldBeTrue();

        list.Items.ShouldBeEmpty();
        list.UpdatedAt.ShouldBe(T0.AddDays(1));
        list.RemoveItem(item.Id, T0.AddDays(2)).ShouldBeFalse();
        list.UpdatedAt.ShouldBe(T0.AddDays(1));
    }

    [Fact]
    public void FindItem_returns_null_for_unknown_item()
    {
        UserList.CreateFavorites(Owner, T0).FindItem(Guid.NewGuid()).ShouldBeNull();
    }
}
