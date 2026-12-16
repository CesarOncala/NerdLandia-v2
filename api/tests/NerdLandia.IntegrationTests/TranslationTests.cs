using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

/// <summary>English catalog texts are machine-translated (fake endpoint here); failures never break the response.</summary>
public class TranslationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Game_details_come_back_with_translated_overview_and_genres()
    {
        var factory = fixture.CreateFactory();

        var details = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/catalog/game/7346"))!;

        details["overview"]!.GetValue<string>().ShouldStartWith("[pt] The Legend of Zelda: Breath of the Wild is the first 3D");
        details["overviewLanguage"]!.GetValue<string>().ShouldBe("pt");
        details["genres"]!.AsArray().Select(g => g!.GetValue<string>()).ShouldBe(["Quebra-cabeça", "Aventura"]);
        details["similar"]![0]!["genres"]!.AsArray().ShouldAllBe(g => !g!.GetValue<string>().StartsWith("[pt] "));
        factory.Translate.Requests.Count.ShouldBeGreaterThan(0);
        factory.Translate.Requests.ShouldAllBe(r => r.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Portuguese_tmdb_texts_are_not_sent_for_translation()
    {
        var factory = fixture.CreateFactory();

        var details = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/catalog/movie/155"))!;

        details["overview"]!.GetValue<string>().ShouldStartWith("Após dois anos");
        details["overviewLanguage"]!.GetValue<string>().ShouldBe("pt");
        factory.Translate.Requests.ShouldNotContain(r => r.Body.Contains("Ap%C3%B3s", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Trending_translates_games_and_english_fallbacks_only()
    {
        var factory = fixture.CreateFactory();

        var items = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=all"))!["items"]!.AsArray();

        items.Where(i => i!["type"]!.GetValue<string>() == "game")
            .ShouldAllBe(i => i!["overview"]!.GetValue<string>().StartsWith("[pt] ", StringComparison.Ordinal));
        items.Where(i => i!["type"]!.GetValue<string>() == "movie")
            .ShouldAllBe(i => !i!["overview"]!.GetValue<string>().StartsWith("[pt] ", StringComparison.Ordinal));
        items.ShouldAllBe(i => i!["overviewLanguage"] == null || i["overviewLanguage"]!.GetValue<string>() == "pt");
    }

    [Fact]
    public async Task Translation_outage_returns_the_original_text()
    {
        var factory = fixture.CreateFactory(f => f.Translate.Down = true);

        using var response = await factory.CreateClient().GetAsync("/api/catalog/game/7346");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var details = await response.JsonAsync();
        details["overview"]!.GetValue<string>().ShouldStartWith("The Legend of Zelda: Breath of the Wild");
        details["overviewLanguage"]!.GetValue<string>().ShouldBe("en");
        // Genres come from the fixed table, so they are Portuguese even when the translator is down.
        details["genres"]!.AsArray().Select(g => g!.GetValue<string>()).ShouldBe(["Quebra-cabeça", "Aventura"]);
    }

    [Fact]
    public async Task Translation_can_be_disabled()
    {
        var factory = fixture.CreateFactory(f => f.TranslationEnabled = false);

        var details = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/catalog/game/7346"))!;

        details["overviewLanguage"]!.GetValue<string>().ShouldBe("en");
        factory.Translate.Requests.ShouldBeEmpty();
    }
}
