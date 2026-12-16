using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

public class ListsTests(ApiFixture fixture)
{
    [Fact]
    public async Task Create_list_returns_201_with_summary_and_location()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await user.Client.PostAsJsonAsync("/api/lists", new { name = "  Animes 2026 ", description = "Para maratonar" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var list = await response.JsonAsync();
        response.Headers.Location!.ToString().ShouldBe($"/api/lists/{list["id"]}");
        list["name"]!.GetValue<string>().ShouldBe("Animes 2026");
        list["description"]!.GetValue<string>().ShouldBe("Para maratonar");
        list["kind"]!.GetValue<string>().ShouldBe("custom");
        list["itemCount"]!.GetValue<int>().ShouldBe(0);
        list["coverUrls"]!.AsArray().ShouldBeEmpty();
        list["updatedAt"]!.GetValue<string>().ShouldEndWith("Z");
    }

    [Fact]
    public async Task Lists_are_sorted_favorites_first_then_most_recently_updated()
    {
        var user = await fixture.Api.RegisterAsync();
        var first = await user.CreateListAsync("Primeira");
        var second = await user.CreateListAsync("Segunda");
        await user.AddItemAsync(first, "movie:155");

        var lists = (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!;

        lists.Select(l => l!["name"]!.GetValue<string>()).ShouldBe(["Favoritos", "Primeira", "Segunda"]);
        lists[1]!["id"]!.GetValue<string>().ShouldBe(first);
        lists[2]!["id"]!.GetValue<string>().ShouldBe(second);
    }

    [Fact]
    public async Task List_names_are_unique_per_user_ignoring_case()
    {
        var user = await fixture.Api.RegisterAsync();
        await user.CreateListAsync("Jogos");

        using var duplicate = await user.Client.PostAsJsonAsync("/api/lists", new { name = "JOGOS" });
        using var favorites = await user.Client.PostAsJsonAsync("/api/lists", new { name = "favoritos" });

        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await duplicate.JsonAsync())["code"]!.GetValue<string>().ShouldBe("list_name_taken");
        favorites.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var other = await fixture.Api.RegisterAsync();
        (await other.CreateListAsync("Jogos")).ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Create_list_validates_name_and_description()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await user.Client.PostAsJsonAsync("/api/lists", new { name = "", description = new string('d', 281) });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.JsonAsync())["errors"]!.AsObject();
        errors.ContainsKey("name").ShouldBeTrue();
        errors.ContainsKey("description").ShouldBeTrue();
    }

    [Fact]
    public async Task Update_and_get_list()
    {
        var user = await fixture.Api.RegisterAsync();
        var listId = await user.CreateListAsync("Velho");

        using var update = await user.Client.PutAsJsonAsync($"/api/lists/{listId}", new { name = "Novo", description = (string?)null });
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await update.JsonAsync())["name"]!.GetValue<string>().ShouldBe("Novo");

        var details = (await user.Client.GetFromJsonAsync<JsonObject>($"/api/lists/{listId}"))!;
        details["name"]!.GetValue<string>().ShouldBe("Novo");
        details["description"].ShouldBeNull();
        details["items"]!.AsArray().ShouldBeEmpty();
    }

    [Fact]
    public async Task Renaming_to_an_existing_name_conflicts()
    {
        var user = await fixture.Api.RegisterAsync();
        await user.CreateListAsync("A");
        var b = await user.CreateListAsync("B");

        using var response = await user.Client.PutAsJsonAsync($"/api/lists/{b}", new { name = "a" });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Delete_custom_list_returns_204_then_404()
    {
        var user = await fixture.Api.RegisterAsync();
        var listId = await user.CreateListAsync("Temporária");
        await user.AddItemAsync(listId, "tv:1399");

        using var delete = await user.Client.DeleteAsync($"/api/lists/{listId}");
        using var get = await user.Client.GetAsync($"/api/lists/{listId}");

        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        get.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Deleting_favorites_returns_409()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();

        using var response = await user.Client.DeleteAsync($"/api/lists/{favorites}");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("favorites_cannot_be_deleted");
        (await user.Client.GetAsync($"/api/lists/{favorites}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Add_item_copies_title_and_images_from_the_catalog()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();

        using var response = await user.Client.PostAsJsonAsync($"/api/lists/{favorites}/items", new { catalogId = "movie:155" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var item = await response.JsonAsync();
        response.Headers.Location!.ToString().ShouldBe($"/api/lists/{favorites}/items/{item["id"]}");
        item["catalogId"]!.GetValue<string>().ShouldBe("movie:155");
        item["type"]!.GetValue<string>().ShouldBe("movie");
        item["title"]!.GetValue<string>().ShouldBe("Batman: O Cavaleiro das Trevas");
        item["posterUrl"]!.GetValue<string>().ShouldBe("https://image.tmdb.org/t/p/w500/dutnVGV9ljCZh84bkTE1TVZ4s4Y.jpg");
        item["backdropUrl"]!.GetValue<string>().ShouldBe("https://image.tmdb.org/t/p/w1280/cfT29Im5VDvjE0RpyKOSdCKZal7.jpg");
        item["releaseYear"]!.GetValue<int>().ShouldBe(2008);
        item["status"]!.GetValue<string>().ShouldBe("planned");
        item["rating"].ShouldBeNull();
        item["review"].ShouldBeNull();
        item["progress"].ShouldBeNull();

        var summary = (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))![0]!;
        summary["itemCount"]!.GetValue<int>().ShouldBe(1);
        summary["coverUrls"]!.AsArray().Select(u => u!.GetValue<string>()).ShouldBe([item["posterUrl"]!.GetValue<string>()]);
    }

    [Fact]
    public async Task Add_game_with_explicit_status()
    {
        var user = await fixture.Api.RegisterAsync();
        var listId = await user.CreateListAsync("Backlog");

        var item = await user.AddItemAsync(listId, "game:7346", "inProgress");

        item["type"]!.GetValue<string>().ShouldBe("game");
        item["title"]!.GetValue<string>().ShouldBe("The Legend of Zelda: Breath of the Wild");
        item["posterUrl"]!.GetValue<string>().ShouldBe("https://images.igdb.com/igdb/image/upload/t_cover_big/co3p2d.jpg");
        item["status"]!.GetValue<string>().ShouldBe("inProgress");
    }

    [Fact]
    public async Task Adding_the_same_item_twice_returns_409()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        await user.AddItemAsync(favorites, "tv:1399");

        using var response = await user.Client.PostAsJsonAsync($"/api/lists/{favorites}/items", new { catalogId = "tv:1399" });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("item_already_in_list");
    }

    [Theory]
    [InlineData("""{"catalogId":"movie"}""", "catalogId")]
    [InlineData("""{"catalogId":"anime:1"}""", "catalogId")]
    [InlineData("""{"catalogId":"movie:999"}""", "catalogId")]
    public async Task Add_item_validation(string body, string field)
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();

        using var response = await user.Client.PostAsync($"/api/lists/{favorites}/items", new StringContent(body, Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.JsonAsync())["errors"]![field].ShouldNotBeNull();
    }

    [Fact]
    public async Task Add_item_with_unknown_status_returns_400()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();

        using var response = await user.Client.PostAsync(
            $"/api/lists/{favorites}/items",
            new StringContent("""{"catalogId":"movie:155","status":"watching"}""", Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Patch_updates_only_sent_fields_and_null_clears()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var item = await user.AddItemAsync(favorites, "tv:1399");
        var url = $"/api/lists/{favorites}/items/{item["id"]}";

        var first = await (await user.Client.PatchAsJsonAsync(url, new { status = "completed", rating = 5, review = "Épico", progress = 73 })).JsonAsync();
        first["status"]!.GetValue<string>().ShouldBe("completed");
        first["rating"]!.GetValue<int>().ShouldBe(5);
        first["review"]!.GetValue<string>().ShouldBe("Épico");
        first["progress"]!.GetValue<int>().ShouldBe(73);

        using var second = await user.Client.PatchAsync(url, new StringContent("""{"rating":null}""", Encoding.UTF8, "application/json"));
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cleared = await second.JsonAsync();
        cleared["rating"].ShouldBeNull();
        cleared["status"]!.GetValue<string>().ShouldBe("completed");
        cleared["review"]!.GetValue<string>().ShouldBe("Épico");
        cleared["progress"]!.GetValue<int>().ShouldBe(73);
        DateTime.Parse(cleared["updatedAt"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBeGreaterThanOrEqualTo(DateTime.Parse(item["addedAt"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture));

        var details = (await user.Client.GetFromJsonAsync<JsonObject>($"/api/lists/{favorites}"))!;
        details["items"]![0]!["review"]!.GetValue<string>().ShouldBe("Épico");
    }

    [Theory]
    [InlineData("""{"rating":6}""", "rating")]
    [InlineData("""{"rating":0}""", "rating")]
    [InlineData("""{"progress":-1}""", "progress")]
    [InlineData("""{"status":null}""", "status")]
    public async Task Patch_validation_errors(string body, string field)
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var item = await user.AddItemAsync(favorites, "movie:155");

        using var response = await user.Client.PatchAsync($"/api/lists/{favorites}/items/{item["id"]}", new StringContent(body, Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.JsonAsync())["errors"]![field].ShouldNotBeNull();
    }

    [Fact]
    public async Task Patch_review_longer_than_2000_returns_400()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var item = await user.AddItemAsync(favorites, "movie:155");

        using var response = await user.Client.PatchAsJsonAsync($"/api/lists/{favorites}/items/{item["id"]}", new { review = new string('r', 2001) });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Delete_item_returns_204_and_item_is_gone()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var item = await user.AddItemAsync(favorites, "movie:155");
        var url = $"/api/lists/{favorites}/items/{item["id"]}";

        (await user.Client.DeleteAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await user.Client.DeleteAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await user.Client.PatchAsJsonAsync(url, new { rating = 3 })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await user.Client.GetFromJsonAsync<JsonObject>($"/api/lists/{favorites}"))!["itemCount"]!.GetValue<int>().ShouldBe(0);
    }

    [Fact]
    public async Task Membership_lists_where_the_item_is()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var backlog = await user.CreateListAsync("Backlog");
        var inFavorites = await user.AddItemAsync(favorites, "game:7346");
        await user.AddItemAsync(backlog, "game:7346", "onHold");
        await user.AddItemAsync(backlog, "movie:155");

        var memberships = (await user.Client.GetFromJsonAsync<JsonArray>("/api/catalog/game/7346/membership"))!;

        memberships.Count.ShouldBe(2);
        memberships[0]!["listId"]!.GetValue<string>().ShouldBe(favorites);
        memberships[0]!["listName"]!.GetValue<string>().ShouldBe("Favoritos");
        memberships[0]!["itemId"]!.GetValue<string>().ShouldBe(inFavorites["id"]!.GetValue<string>());
        memberships[0]!["status"]!.GetValue<string>().ShouldBe("planned");
        memberships[1]!["status"]!.GetValue<string>().ShouldBe("onHold");

        (await user.Client.GetFromJsonAsync<JsonArray>("/api/catalog/tv/1399/membership"))!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Stats_summarize_the_users_items()
    {
        var user = await fixture.Api.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        var other = await user.CreateListAsync("Outra");
        var movie = await user.AddItemAsync(favorites, "movie:155");
        await user.AddItemAsync(other, "movie:155");
        var game = await user.AddItemAsync(other, "game:7346");
        await user.Client.PatchAsJsonAsync($"/api/lists/{favorites}/items/{movie["id"]}", new { status = "completed", rating = 5 });
        await user.Client.PatchAsJsonAsync($"/api/lists/{other}/items/{game["id"]}", new { rating = 4 });

        var stats = (await user.Client.GetFromJsonAsync<JsonObject>("/api/me/stats"))!;

        stats["totalItems"]!.GetValue<int>().ShouldBe(2);
        stats["byStatus"]!["completed"]!.GetValue<int>().ShouldBe(1);
        stats["byStatus"]!["planned"]!.GetValue<int>().ShouldBe(1);
        stats["byStatus"]!["inProgress"]!.GetValue<int>().ShouldBe(0);
        stats["byType"]!["movie"]!.GetValue<int>().ShouldBe(1);
        stats["byType"]!["game"]!.GetValue<int>().ShouldBe(1);
        stats["byType"]!["tv"]!.GetValue<int>().ShouldBe(0);
        stats["averageRating"]!.GetValue<double>().ShouldBe(4.5);
        stats["topGenres"]!.AsArray().Select(g => g!["name"]!.GetValue<string>()).ShouldContain("Ação");
        stats["recentlyUpdated"]!.AsArray().Count.ShouldBe(2);
    }

    [Fact]
    public async Task Stats_for_a_new_user_are_empty()
    {
        var user = await fixture.Api.RegisterAsync();

        var stats = (await user.Client.GetFromJsonAsync<JsonObject>("/api/me/stats"))!;

        stats["totalItems"]!.GetValue<int>().ShouldBe(0);
        stats["averageRating"].ShouldBeNull();
        stats["byStatus"]!.AsObject().Count.ShouldBe(5);
    }

    [Fact]
    public async Task Unknown_list_returns_404()
    {
        var user = await fixture.Api.RegisterAsync();

        (await user.Client.GetAsync($"/api/lists/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await user.Client.GetAsync("/api/lists/not-a-guid")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
