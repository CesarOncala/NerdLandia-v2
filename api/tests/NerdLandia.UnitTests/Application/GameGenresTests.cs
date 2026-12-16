using NerdLandia.Application.Catalog;

namespace NerdLandia.UnitTests.Application;

public class GameGenresTests
{
    [Theory]
    [InlineData("Shooter", "Tiro")]
    [InlineData("Role-playing (RPG)", "RPG")]
    [InlineData("Puzzle", "Quebra-cabeça")]
    [InlineData("  adventure ", "Aventura")]
    [InlineData("Turn-based strategy (TBS)", "Estratégia por turnos")]
    public void Known_igdb_genres_get_their_portuguese_name(string genre, string expected) =>
        GameGenres.Localize(genre).ShouldBe(expected);

    [Fact]
    public void Unknown_genres_keep_their_name() =>
        GameGenres.Localize(" Battle royale ").ShouldBe("Battle royale");

    [Theory]
    [InlineData("Aventura", true)]
    [InlineData("quebra-cabeça", true)]
    [InlineData("Adventure", false)]
    [InlineData("Battle royale", false)]
    public void Recognizes_already_localized_names(string genre, bool expected) =>
        GameGenres.IsLocalized(genre).ShouldBe(expected);
}
