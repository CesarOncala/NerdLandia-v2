using NerdLandia.Application.Steam;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Application;

public class SteamImportServiceTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(59, 0)]
    [InlineData(60, 1)]
    [InlineData(12000, 200)]
    public void Progress_is_whole_hours_played(int minutes, int expected)
    {
        SteamImportService.ProgressFor(new SteamOwnedGame(1, "x", minutes)).ShouldBe(expected);
    }

    [Fact]
    public void List_name_gets_a_suffix_when_taken()
    {
        SteamImportService.FreeListName([]).ShouldBe(ListRules.SteamLibraryName);
        SteamImportService.FreeListName(["FAVORITOS", "BIBLIOTECA STEAM"]).ShouldBe("Biblioteca Steam (2)");
        SteamImportService.FreeListName(["BIBLIOTECA STEAM", "BIBLIOTECA STEAM (2)"]).ShouldBe("Biblioteca Steam (3)");
    }
}
