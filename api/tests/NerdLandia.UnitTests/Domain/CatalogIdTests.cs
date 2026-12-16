using NerdLandia.Domain.Catalog;

namespace NerdLandia.UnitTests.Domain;

public class CatalogIdTests
{
    [Theory]
    [InlineData("movie:155", MediaType.Movie, 155L, MediaSource.Tmdb)]
    [InlineData("tv:1399", MediaType.Tv, 1399L, MediaSource.Tmdb)]
    [InlineData("game:1020", MediaType.Game, 1020L, MediaSource.Igdb)]
    [InlineData("MOVIE:7", MediaType.Movie, 7L, MediaSource.Tmdb)]
    public void TryParse_accepts_valid_ids(string value, MediaType type, long sourceId, MediaSource source)
    {
        CatalogId.TryParse(value, out var id).ShouldBeTrue();

        id.Type.ShouldBe(type);
        id.SourceId.ShouldBe(sourceId);
        id.Source.ShouldBe(source);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("movie")]
    [InlineData("movie:")]
    [InlineData(":155")]
    [InlineData("book:1")]
    [InlineData("movie:0")]
    [InlineData("movie:-5")]
    [InlineData("movie:+5")]
    [InlineData("movie:abc")]
    [InlineData("movie:1.5")]
    [InlineData("movie: 155")]
    [InlineData("movie:155:1")]
    [InlineData("game:99999999999999999999999999")]
    public void TryParse_rejects_invalid_ids(string? value)
    {
        CatalogId.TryParse(value, out _).ShouldBeFalse();
    }

    [Fact]
    public void ToString_uses_contract_format_and_round_trips()
    {
        var id = new CatalogId(MediaType.Tv, 1399);

        id.ToString().ShouldBe("tv:1399");
        CatalogId.Parse(id.ToString()).ShouldBe(id);
    }

    [Fact]
    public void Parse_throws_FormatException_for_invalid_value()
    {
        Should.Throw<FormatException>(() => CatalogId.Parse("nope"));
    }

    [Fact]
    public void Constructor_rejects_non_positive_source_ids()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new CatalogId(MediaType.Game, 0));
    }

    [Fact]
    public void Ids_with_same_type_and_number_are_equal()
    {
        new CatalogId(MediaType.Movie, 1).ShouldBe(CatalogId.Parse("movie:1"));
        new CatalogId(MediaType.Movie, 1).ShouldNotBe(new CatalogId(MediaType.Tv, 1));
    }

    [Theory]
    [InlineData("movie", true)]
    [InlineData(" Tv ", true)]
    [InlineData("GAME", true)]
    [InlineData("anime", false)]
    [InlineData(null, false)]
    public void MediaTypes_TryParse(string? value, bool expected)
    {
        MediaTypes.TryParse(value, out _).ShouldBe(expected);
    }
}
