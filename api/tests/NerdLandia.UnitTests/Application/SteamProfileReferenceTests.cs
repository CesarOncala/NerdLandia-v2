using NerdLandia.Application.Steam;

namespace NerdLandia.UnitTests.Application;

public class SteamProfileReferenceTests
{
    [Theory]
    [InlineData("76561197960287930", "76561197960287930", null)]
    [InlineData("  76561197960287930 ", "76561197960287930", null)]
    [InlineData("https://steamcommunity.com/profiles/76561197960287930", "76561197960287930", null)]
    [InlineData("https://steamcommunity.com/profiles/76561197960287930/", "76561197960287930", null)]
    [InlineData("steamcommunity.com/profiles/76561197960287930/games/?tab=all", null, null)]
    [InlineData("http://www.steamcommunity.com/profiles/76561197960287930?l=brazilian", "76561197960287930", null)]
    [InlineData("https://steamcommunity.com/id/exemplo/", null, "exemplo")]
    [InlineData("https://STEAMCOMMUNITY.com/id/Ex_emplo-1", null, "Ex_emplo-1")]
    [InlineData("exemplo", null, "exemplo")]
    public void Parses_supported_formats(string input, string? steamId, string? vanity)
    {
        var ok = SteamProfileReference.TryParse(input, out var reference);

        if (steamId is null && vanity is null)
        {
            ok.ShouldBeFalse(); // sub-pages of a profile are not accepted
            return;
        }

        ok.ShouldBeTrue();
        reference!.SteamId.ShouldBe(steamId);
        reference.VanityName.ShouldBe(vanity);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a")]
    [InlineData("nome com espaço")]
    [InlineData("https://steamcommunity.com/profiles/123")]
    [InlineData("https://example.com/id/exemplo")]
    [InlineData("um-nome-personalizado-longo-demais-para-a-steam")]
    public void Rejects_invalid_input(string? input)
    {
        SteamProfileReference.TryParse(input, out var reference).ShouldBeFalse();
        reference.ShouldBeNull();
    }

    [Fact]
    public void Rejects_very_long_input()
    {
        SteamProfileReference.TryParse(new string('a', 201), out _).ShouldBeFalse();
    }
}
