using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Common;
using NerdLandia.Application.Steam;
using NerdLandia.Infrastructure.Steam;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class SteamWebApiClientTests
{
    private static SteamWebApiClient Client(FakeHttpHandler http, string? key = "test-steam-key") =>
        new(new HttpClient(http), Options.Create(new SteamOptions { ApiKey = key }), NullLogger<SteamWebApiClient>.Instance);

    [Fact]
    public void Vanity_resolution_parses_match_and_no_match()
    {
        SteamWebApiClient.ParseResolveVanity(Fixtures.Read("steam/resolve_vanity_ok.json")).ShouldBe(SteamBackends.PublicId);
        SteamWebApiClient.ParseResolveVanity(Fixtures.Read("steam/resolve_vanity_no_match.json")).ShouldBeNull();
    }

    [Fact]
    public void Player_summary_reports_visibility()
    {
        SteamWebApiClient.ParsePlayerSummary(Fixtures.Read("steam/player_summaries.json"), SteamBackends.PublicId)
            .ShouldBe(new NerdLandia.Application.Abstractions.SteamProfileSummary(SteamBackends.PublicId, true));
        SteamWebApiClient.ParsePlayerSummary(Fixtures.Read("steam/player_summaries_empty.json"), SteamBackends.PublicId).ShouldBeNull();
        SteamWebApiClient.ParsePlayerSummary("""{"response":{"players":[{"steamid":"1","communityvisibilitystate":1}]}}""", "1")!.IsPublic.ShouldBeFalse();
        SteamWebApiClient.ParsePlayerSummary("""{"response":{}}""", "1").ShouldBeNull();
    }

    [Fact]
    public void Owned_games_parse_playtime_and_private_libraries()
    {
        var games = SteamWebApiClient.ParseOwnedGames(Fixtures.Read("steam/owned_games.json"))!;

        games.Count.ShouldBe(5);
        games.ShouldContain(new SteamOwnedGame(1245620, "ELDEN RING", 12000));
        games.ShouldContain(new SteamOwnedGame(367520, "Hollow Knight", 0));
        SteamWebApiClient.ParseOwnedGames(Fixtures.Read("steam/owned_games_private.json")).ShouldBeNull();
        SteamWebApiClient.ParseOwnedGames("""{"response":{"games":[{"name":"no id"},{"appid":0},{"appid":10,"playtime_forever":-5}]}}""")!
            .ShouldBe([new SteamOwnedGame(10, null, 0)]);
    }

    [Fact]
    public async Task Calls_send_the_key_and_the_expected_parameters()
    {
        var http = SteamBackends.WebApi(SteamBackends.DefaultOwnedGames());
        var client = Client(http);

        (await client.ResolveVanityUrlAsync("exemplo", CancellationToken.None)).ShouldBe(SteamBackends.PublicId);
        (await client.GetProfileAsync(SteamBackends.PublicId, CancellationToken.None))!.IsPublic.ShouldBeTrue();
        (await client.GetOwnedGamesAsync(SteamBackends.PublicId, CancellationToken.None))!.Count.ShouldBe(5);

        http.Requests.ShouldAllBe(r => r.HasQuery("key", "test-steam-key") && r.Uri.Host == "api.steampowered.com");
        http.Requests.Single(r => r.Path.Contains("GetOwnedGames")).HasQuery("include_played_free_games", "1").ShouldBeTrue();
        http.Requests.Single(r => r.Path.Contains("GetOwnedGames")).HasQuery("include_appinfo", "1").ShouldBeTrue();
    }

    [Fact]
    public async Task Missing_key_is_not_configured()
    {
        var ex = await Should.ThrowAsync<ServiceUnavailableException>(() => Client(new FakeHttpHandler(), key: " ").GetProfileAsync("1", CancellationToken.None));
        ex.Code.ShouldBe("steam_not_configured");
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "{}")]
    [InlineData(HttpStatusCode.OK, "<html>")]
    [InlineData(HttpStatusCode.OK, """{"unexpected":true}""")]
    public async Task Steam_errors_become_unavailable(HttpStatusCode status, string body)
    {
        var http = new FakeHttpHandler().On(_ => true, _ => new HttpResponseMessage(status) { Content = new StringContent(body) });

        var ex = await Should.ThrowAsync<ServiceUnavailableException>(() => Client(http).ResolveVanityUrlAsync("x", CancellationToken.None));
        ex.Code.ShouldBe("steam_unavailable");
        ex.Message.ShouldNotContain("test-steam-key");
    }

    [Fact]
    public async Task Transport_errors_become_unavailable()
    {
        var http = new FakeHttpHandler { Down = true };

        var ex = await Should.ThrowAsync<ServiceUnavailableException>(() => Client(http).GetOwnedGamesAsync("1", CancellationToken.None));
        ex.Code.ShouldBe("steam_unavailable");
    }
}
