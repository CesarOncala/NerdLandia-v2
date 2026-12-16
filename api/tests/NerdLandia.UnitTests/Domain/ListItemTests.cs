using NerdLandia.Domain.Common;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Domain;

public class ListItemTests
{
    private static readonly DateTime T0 = new(2026, 12, 16, 18, 0, 0, DateTimeKind.Utc);

    private static ListItem NewItem(CatalogSnapshot? snapshot = null) =>
        UserList.CreateFavorites(Guid.NewGuid(), T0).AddItem(snapshot ?? UserListTests.Snapshot(), ListItemStatus.Planned, T0);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Rating_accepts_one_to_five_stars(int rating)
    {
        var item = NewItem();

        item.Rate(rating, T0.AddMinutes(1));

        item.Rating.ShouldBe(rating);
        item.UpdatedAt.ShouldBe(T0.AddMinutes(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Rating_outside_range_is_rejected(int rating)
    {
        var ex = Should.Throw<DomainValidationException>(() => NewItem().Rate(rating, T0));
        ex.Field.ShouldBe("rating");
    }

    [Fact]
    public void Rating_can_be_cleared()
    {
        var item = NewItem();
        item.Rate(4, T0);

        item.Rate(null, T0);

        item.Rating.ShouldBeNull();
    }

    [Fact]
    public void Review_accepts_up_to_2000_characters_and_trims()
    {
        var item = NewItem();

        item.WriteReview("  " + new string('r', 2000) + "  ", T0);

        item.Review!.Length.ShouldBe(2000);
    }

    [Fact]
    public void Review_longer_than_2000_characters_is_rejected()
    {
        var ex = Should.Throw<DomainValidationException>(() => NewItem().WriteReview(new string('r', 2001), T0));
        ex.Field.ShouldBe("review");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_review_clears_it(string? review)
    {
        var item = NewItem();
        item.WriteReview("Muito bom", T0);

        item.WriteReview(review, T0);

        item.Review.ShouldBeNull();
    }

    [Fact]
    public void Progress_must_not_be_negative()
    {
        var item = NewItem();

        item.SetProgress(0, T0);
        item.Progress.ShouldBe(0);
        item.SetProgress(null, T0);
        item.Progress.ShouldBeNull();
        Should.Throw<DomainValidationException>(() => item.SetProgress(-1, T0)).Field.ShouldBe("progress");
    }

    [Fact]
    public void ChangeStatus_updates_status_and_timestamp()
    {
        var item = NewItem();

        item.ChangeStatus(ListItemStatus.Completed, T0.AddDays(2));

        item.Status.ShouldBe(ListItemStatus.Completed);
        item.UpdatedAt.ShouldBe(T0.AddDays(2));
    }

    [Fact]
    public void Undefined_status_is_rejected()
    {
        Should.Throw<DomainValidationException>(() => NewItem().ChangeStatus((ListItemStatus)42, T0)).Field.ShouldBe("status");
    }

    [Fact]
    public void Snapshot_is_sanitized()
    {
        var snapshot = new CatalogSnapshot(
            NerdLandia.Domain.Catalog.CatalogId.Parse("game:1"),
            "  Zelda  ",
            "https://example.com/" + new string('x', 600),
            "  ",
            1986,
            ["Adventure", "Adventure", " ", "RPG"]);

        var item = NewItem(snapshot);

        item.Title.ShouldBe("Zelda");
        item.PosterUrl.ShouldBeNull();
        item.BackdropUrl.ShouldBeNull();
        item.Genres.ShouldBe(["Adventure", "RPG"]);
    }

    [Fact]
    public void Title_is_required()
    {
        var snapshot = UserListTests.Snapshot() with { Title = " " };

        Should.Throw<DomainValidationException>(() => NewItem(snapshot)).Field.ShouldBe("title");
    }
}
