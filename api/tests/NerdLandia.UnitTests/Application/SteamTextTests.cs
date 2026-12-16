using NerdLandia.Application.Steam;

namespace NerdLandia.UnitTests.Application;

public class SteamTextTests
{
    [Theory]
    [InlineData("https://store.steampowered.com/app/1245620", 1245620L)]
    [InlineData("https://store.steampowered.com/app/1245620/ELDEN_RING/", 1245620L)]
    [InlineData("http://store.steampowered.com/app/570?l=brazilian", 570L)]
    [InlineData("https://store.steampowered.com/sub/12345/", null)]
    [InlineData("https://store.steampowered.com/app/0/", null)]
    [InlineData("https://steamcommunity.com/app/570", null)]
    [InlineData("https://evil.example/?u=https://store.steampowered.com/app/570", null)]
    [InlineData(null, null)]
    public void Extracts_app_id_from_store_urls(string? url, long? expected)
    {
        SteamText.AppIdFromStoreUrl(url).ShouldBe(expected);
    }

    [Fact]
    public void Store_url_is_canonical()
    {
        SteamText.StoreUrl(570).ShouldBe("https://store.steampowered.com/app/570/");
    }

    [Theory]
    [InlineData("O NOVO RPG DE AÇÃO E FANTASIA. Levante-se, Maculado, e seja guiado pela graça para portar o poder do Anel Prístino.", true)]
    [InlineData("Você herdou a antiga fazenda do seu avô em Stardew Valley.", true)]
    [InlineData("Forje seu caminho em Hollow Knight! Uma aventura de ação épica em um vasto reino arruinado de insetos e heróis.", true)]
    [InlineData("THE NEW FANTASY ACTION RPG. Rise, Tarnished, and be guided by grace to brandish the power of the Elden Ring.", false)]
    [InlineData("Every day, millions of players worldwide enter battle as one of over a hundred Dota heroes.", false)]
    [InlineData("ELDEN RING", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Tells_portuguese_from_english(string? text, bool expected)
    {
        SteamText.LooksPortuguese(text).ShouldBe(expected);
    }
}
