using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

/// <summary>A user can never see or change another user's lists: every attempt looks like a missing resource (404).</summary>
public class OwnershipTests(ApiFixture fixture)
{
    [Fact]
    public async Task Another_users_lists_and_items_are_invisible_and_untouchable()
    {
        var alice = await fixture.Api.RegisterAsync("Alice");
        var bob = await fixture.Api.RegisterAsync("Bob");
        var aliceList = await alice.CreateListAsync("Privada");
        var aliceFavorites = await alice.FavoritesIdAsync();
        var item = await alice.AddItemAsync(aliceList, "movie:155");
        var itemUrl = $"/api/lists/{aliceList}/items/{item["id"]}";

        (await bob.Client.GetAsync($"/api/lists/{aliceList}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.PutAsJsonAsync($"/api/lists/{aliceList}", new { name = "Hackeada" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.DeleteAsync($"/api/lists/{aliceList}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.DeleteAsync($"/api/lists/{aliceFavorites}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.PostAsJsonAsync($"/api/lists/{aliceList}/items", new { catalogId = "tv:1399" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.PatchAsJsonAsync(itemUrl, new { rating = 1 })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.Client.DeleteAsync(itemUrl)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var bobFavorites = await bob.FavoritesIdAsync();
        (await bob.Client.PatchAsJsonAsync($"/api/lists/{bobFavorites}/items/{item["id"]}", new { rating = 1 })).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var bobLists = (await bob.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!;
        bobLists.Select(l => l!["id"]!.GetValue<string>()).ShouldBe([bobFavorites]);
        (await bob.Client.GetFromJsonAsync<JsonArray>("/api/catalog/movie/155/membership"))!.ShouldBeEmpty();
        (await bob.Client.GetFromJsonAsync<JsonObject>("/api/me/stats"))!["totalItems"]!.GetValue<int>().ShouldBe(0);

        var untouched = (await alice.Client.GetFromJsonAsync<JsonObject>($"/api/lists/{aliceList}"))!;
        untouched["name"]!.GetValue<string>().ShouldBe("Privada");
        untouched["items"]!.AsArray().ShouldHaveSingleItem()!["rating"].ShouldBeNull();
    }
}
