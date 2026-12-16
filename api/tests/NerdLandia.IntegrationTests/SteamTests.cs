using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;
using NerdLandia.Tests.Shared;

namespace NerdLandia.IntegrationTests;

/// <summary>Steam store data on game details and the library import (Steam and IGDB are in-memory fakes).</summary>
public class SteamTests(ApiFixture fixture)
{
    private const string ImportUrl = "/api/me/steam/import";

    private static async Task<HttpResponseMessage> ImportAsync(TestUser user, string? profile) =>
        await user.Client.PostAsJsonAsync(ImportUrl, new { profile });

    private static async Task<JsonNode> ImportOkAsync(TestUser user, string profile)
    {
        using var response = await ImportAsync(user, profile);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.JsonAsync();
    }

    private static async Task<JsonArray> ItemsAsync(TestUser user, string listId) =>
        (await user.Client.GetFromJsonAsync<JsonObject>($"/api/lists/{listId}"))!["items"]!.AsArray();

    private static JsonNode Item(JsonArray items, string catalogId) =>
        items.Single(i => i!["catalogId"]!.GetValue<string>() == catalogId)!;

    [Fact]
    public async Task Game_details_carry_the_steam_block_and_the_steam_portuguese_synopsis()
    {
        var factory = fixture.CreateFactory();

        var details = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/catalog/game/119133"))!;

        var steam = details["steam"]!;
        steam.ToJsonString().ShouldBe(
            """{"appId":1245620,"storeUrl":"https://store.steampowered.com/app/1245620/","isFree":false,"price":{"currency":"BRL","initial":274.5,"final":274.5,"discountPercent":0},"reviews":{"summary":"Muito positivas","positivePercent":93,"total":843590},"currentPlayers":16490}""");
        details["overview"]!.GetValue<string>().ShouldStartWith("O NOVO RPG DE AÇÃO E FANTASIA.");
        details["overviewLanguage"]!.GetValue<string>().ShouldBe("pt");
        details["websites"]!.AsArray().ShouldContain(w => w!["url"]!.GetValue<string>() == "https://store.steampowered.com/app/1245620");
        factory.Translate.Requests.ShouldNotContain(r => r.Body.Contains("action+RPG+developed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Steam_data_is_cached()
    {
        var factory = fixture.CreateFactory();
        var client = factory.CreateClient();

        await client.GetFromJsonAsync<JsonObject>("/api/catalog/game/119133");
        await client.GetFromJsonAsync<JsonObject>("/api/catalog/game/119133");

        factory.SteamStore.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Games_not_on_steam_and_movies_have_null_steam()
    {
        var factory = fixture.CreateFactory();
        var client = factory.CreateClient();

        (await client.GetFromJsonAsync<JsonObject>("/api/catalog/game/7346"))!["steam"].ShouldBeNull();
        var movie = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/movie/155"))!;
        movie.ContainsKey("steam").ShouldBeTrue();
        movie["steam"].ShouldBeNull();
        factory.SteamStore.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Steam_outage_never_breaks_the_details_page()
    {
        var factory = fixture.CreateFactory(f => f.SteamStore.Down = true);

        using var response = await factory.CreateClient().GetAsync("/api/catalog/game/119133");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var details = await response.JsonAsync();
        details["steam"].ShouldBeNull();
        details["overview"]!.GetValue<string>().ShouldStartWith("[pt] Elden Ring is an action RPG"); // machine translation fallback
    }

    [Fact]
    public async Task Import_creates_the_steam_library_most_played_first()
    {
        var user = await fixture.Api.RegisterAsync();

        var result = await ImportOkAsync(user, "https://steamcommunity.com/id/exemplo/");

        result["steamId"]!.GetValue<string>().ShouldBe(SteamBackends.PublicId);
        result["totalGames"]!.GetValue<int>().ShouldBe(5);
        result["imported"]!.GetValue<int>().ShouldBe(4);
        result["updated"]!.GetValue<int>().ShouldBe(0);
        result["unmatched"]!.GetValue<int>().ShouldBe(1);

        var listId = result["listId"]!.GetValue<string>();
        var summary = (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!.Single(l => l!["id"]!.GetValue<string>() == listId)!;
        summary["name"]!.GetValue<string>().ShouldBe("Biblioteca Steam");
        summary["kind"]!.GetValue<string>().ShouldBe("steam");
        summary["itemCount"]!.GetValue<int>().ShouldBe(4);

        var items = await ItemsAsync(user, listId);
        var elden = Item(items, "game:119133");
        elden["title"]!.GetValue<string>().ShouldBe("Elden Ring");
        elden["status"]!.GetValue<string>().ShouldBe("inProgress");
        elden["progress"]!.GetValue<int>().ShouldBe(200);
        elden["posterUrl"]!.GetValue<string>().ShouldStartWith("https://images.igdb.com/");
        Item(items, "game:17000")["progress"]!.GetValue<int>().ShouldBe(90);
        Item(items, "game:2963")["status"]!.GetValue<string>().ShouldBe("inProgress"); // 59 minutes
        Item(items, "game:2963")["progress"]!.GetValue<int>().ShouldBe(0);
        Item(items, "game:14593")["status"]!.GetValue<string>().ShouldBe("planned");

        var me = (await user.Client.GetFromJsonAsync<JsonObject>("/api/me"))!;
        me["steamId"]!.GetValue<string>().ShouldBe(SteamBackends.PublicId);
    }

    [Fact]
    public async Task Reimport_updates_hours_only_and_keeps_user_edits()
    {
        var factory = fixture.CreateFactory();
        var user = await factory.RegisterAsync();
        var first = await ImportOkAsync(user, SteamBackends.PublicId);
        var listId = first["listId"]!.GetValue<string>();
        var elden = Item(await ItemsAsync(user, listId), "game:119133");
        using (var patch = await user.Client.PatchAsync(
            $"/api/lists/{listId}/items/{elden["id"]!.GetValue<string>()}",
            new StringContent("""{"status":"completed","rating":5,"review":"Obra-prima"}""", Encoding.UTF8, "application/json")))
        {
            patch.EnsureSuccessStatusCode();
        }

        var same = await ImportOkAsync(user, SteamBackends.PublicId);
        same["listId"]!.GetValue<string>().ShouldBe(listId);
        same["imported"]!.GetValue<int>().ShouldBe(0);
        same["updated"]!.GetValue<int>().ShouldBe(0);

        factory.SteamOwnedGames[SteamBackends.PublicId] = SteamBackends.OwnedGames([(1245620, 15000), (413150, 5432), (105600, 60)]);
        var third = await ImportOkAsync(user, "https://steamcommunity.com/profiles/76561197960287930");

        third["imported"]!.GetValue<int>().ShouldBe(0);
        third["updated"]!.GetValue<int>().ShouldBe(1);
        third["unmatched"]!.GetValue<int>().ShouldBe(1);
        var items = await ItemsAsync(user, listId);
        items.Count.ShouldBe(4); // games that left the library are kept
        elden = Item(items, "game:119133");
        elden["progress"]!.GetValue<int>().ShouldBe(250);
        elden["status"]!.GetValue<string>().ShouldBe("completed");
        elden["rating"]!.GetValue<int>().ShouldBe(5);
        elden["review"]!.GetValue<string>().ShouldBe("Obra-prima");
        (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!.Count(l => l!["kind"]!.GetValue<string>() == "steam").ShouldBe(1);
    }

    [Fact]
    public async Task Deleted_steam_library_is_recreated_on_the_next_import()
    {
        var user = await fixture.Api.RegisterAsync();
        var first = await ImportOkAsync(user, SteamBackends.PublicVanity);
        (await user.Client.DeleteAsync($"/api/lists/{first["listId"]!.GetValue<string>()}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var second = await ImportOkAsync(user, SteamBackends.PublicVanity);

        second["listId"]!.GetValue<string>().ShouldNotBe(first["listId"]!.GetValue<string>());
        second["imported"]!.GetValue<int>().ShouldBe(4);
    }

    [Fact]
    public async Task Existing_list_with_the_same_name_gets_a_suffix()
    {
        var user = await fixture.Api.RegisterAsync();
        await user.CreateListAsync("biblioteca steam");

        var result = await ImportOkAsync(user, SteamBackends.PublicVanity);

        var lists = (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!;
        lists.Single(l => l!["id"]!.GetValue<string>() == result["listId"]!.GetValue<string>())!["name"]!.GetValue<string>()
            .ShouldBe("Biblioteca Steam (2)");
    }

    [Fact]
    public async Task Import_respects_the_1000_items_limit_keeping_the_most_played()
    {
        var user = await fixture.Api.RegisterAsync();

        var result = await ImportOkAsync(user, "grande");

        result["totalGames"]!.GetValue<int>().ShouldBe(SteamBackends.BigLibrarySize);
        result["imported"]!.GetValue<int>().ShouldBe(1000);
        result["unmatched"]!.GetValue<int>().ShouldBe(0);
        var items = await ItemsAsync(user, result["listId"]!.GetValue<string>());
        items.Count.ShouldBe(1000);
        items.ShouldContain(i => i!["catalogId"]!.GetValue<string>() == $"game:{SteamBackends.SyntheticAppIdBase}"); // 1100 minutes
        items.ShouldNotContain(i => i!["catalogId"]!.GetValue<string>() == $"game:{SteamBackends.SyntheticAppIdBase + 1099}"); // 1 minute
    }

    [Theory]
    [InlineData(SteamBackends.PrivateProfileId)]
    [InlineData(SteamBackends.PrivateGamesId)]
    public async Task Private_profiles_are_409(string steamId)
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await ImportAsync(user, steamId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("steam_profile_private");
    }

    [Theory]
    [InlineData("ninguem-aqui")]
    [InlineData("76561197960287999")]
    public async Task Unknown_profiles_are_404(string profile)
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await ImportAsync(user, profile);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("não é um perfil")]
    [InlineData("https://example.com/id/exemplo")]
    public async Task Invalid_profile_is_400_under_errors_profile(string? profile)
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await ImportAsync(user, profile);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.JsonAsync())["errors"]!["profile"].ShouldNotBeNull();
    }

    [Fact]
    public async Task Import_without_api_key_is_503_not_configured()
    {
        var factory = fixture.CreateFactory(f => f.SteamApiKey = null);
        var user = await factory.RegisterAsync();

        using var response = await ImportAsync(user, SteamBackends.PublicId);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("steam_not_configured");
        factory.SteamWebApi.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Steam_web_api_outage_is_503_unavailable()
    {
        var factory = fixture.CreateFactory(f => f.SteamWebApi.Down = true);
        var user = await factory.RegisterAsync();

        using var response = await ImportAsync(user, SteamBackends.PublicId);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("steam_unavailable");
    }

    [Fact]
    public async Task Igdb_outage_during_import_is_503()
    {
        var factory = fixture.CreateFactory(f => f.Igdb.Down = true);
        var user = await factory.RegisterAsync();

        using var response = await ImportAsync(user, SteamBackends.PublicId);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Import_requires_login_and_is_rate_limited_per_user()
    {
        var factory = fixture.CreateFactory(f => f.SteamImportPermitLimit = 1);
        using (var anonymous = await factory.CreateClient().PostAsJsonAsync(ImportUrl, new { profile = "exemplo" }))
        {
            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var user = await factory.RegisterAsync();
        (await ImportAsync(user, "exemplo")).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var limited = await ImportAsync(user, "exemplo");
        limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        limited.Headers.Contains("Retry-After").ShouldBeTrue();

        var other = await factory.RegisterAsync();
        (await ImportAsync(other, "exemplo")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
