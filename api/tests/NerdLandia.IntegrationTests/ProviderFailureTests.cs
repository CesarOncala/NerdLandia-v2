using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

/// <summary>A provider outage never turns trending/search into a 500; details answer 503.</summary>
public class ProviderFailureTests(ApiFixture fixture)
{
    [Fact]
    public async Task Igdb_outage_degrades_trending_and_search_and_fails_game_details_with_503()
    {
        var factory = fixture.CreateFactory(f => f.Igdb.Down = true);
        var client = factory.CreateClient();

        var trending = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=all"))!;
        trending["items"]!.AsArray().ShouldNotBeEmpty();
        trending["items"]!.AsArray().ShouldAllBe(i => i!["source"]!.GetValue<string>() == "tmdb");

        var search = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/search?q=batman"))!;
        search["items"]!.AsArray().ShouldNotBeEmpty();
        search["items"]!.AsArray().ShouldAllBe(i => i!["type"]!.GetValue<string>() != "game");

        using var details = await client.GetAsync("/api/catalog/game/7346");
        details.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        details.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        details.Headers.RetryAfter.ShouldNotBeNull();

        (await client.GetAsync("/api/catalog/movie/155")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Tmdb_outage_keeps_games_and_blocks_adding_movies()
    {
        var factory = fixture.CreateFactory(f => f.Tmdb.Down = true);
        var client = factory.CreateClient();

        var trending = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/trending"))!;
        trending["items"]!.AsArray().Select(i => i!["type"]!.GetValue<string>()).Distinct().ShouldBe(["game"]);

        var gamesOnly = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=movie"))!;
        gamesOnly["items"]!.AsArray().ShouldBeEmpty();

        (await client.GetAsync("/api/catalog/tv/1399")).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);

        var user = await factory.RegisterAsync();
        var favorites = await user.FavoritesIdAsync();
        using var add = await user.Client.PostAsJsonAsync($"/api/lists/{favorites}/items", new { catalogId = "movie:155" });
        add.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await user.AddItemAsync(favorites, "game:7346"))["type"]!.GetValue<string>().ShouldBe("game");
    }

    [Fact]
    public async Task Twitch_outage_counts_as_igdb_failure()
    {
        var factory = fixture.CreateFactory(f => f.Twitch.Down = true);
        var client = factory.CreateClient();

        var trending = (await client.GetFromJsonAsync<JsonObject>("/api/catalog/trending?type=game"))!;

        trending["items"]!.AsArray().ShouldBeEmpty();
        (await client.GetAsync("/api/catalog/game/7346")).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Igdb_requests_carry_client_id_and_cached_twitch_token()
    {
        var factory = fixture.CreateFactory();
        var client = factory.CreateClient();

        await client.GetAsync("/api/catalog/game/7346");
        await client.GetAsync("/api/catalog/search?q=zelda&type=game");

        factory.Twitch.Requests.Count.ShouldBe(1);
        factory.Igdb.Requests.ShouldAllBe(r => r.ClientId == "fake-client-id" && r.BearerToken == "fake-access-token-for-tests");
    }
}
