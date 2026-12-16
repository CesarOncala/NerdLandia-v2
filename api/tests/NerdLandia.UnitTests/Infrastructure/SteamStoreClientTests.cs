using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Steam;
using NerdLandia.Infrastructure.Steam;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class SteamStoreClientTests
{
    private static SteamStoreClient Client(FakeHttpHandler http) =>
        new(new HttpClient(http), new SteamThrottle(), Options.Create(new SteamOptions()));

    [Fact]
    public void App_details_parse_price_in_reais_and_portuguese_description()
    {
        var app = SteamStoreClient.ParseAppDetails(Fixtures.Read("steam/appdetails_1245620.json"), 1245620)!;

        app.IsFree.ShouldBeFalse();
        app.Price.ShouldBe(new SteamPriceDto("BRL", 274.5m, 274.5m, 0));
        app.Description!.ShouldStartWith("O NOVO RPG DE AÇÃO E FANTASIA. Levante-se, Maculado");
    }

    [Fact]
    public void Free_games_have_no_price()
    {
        var app = SteamStoreClient.ParseAppDetails(Fixtures.Read("steam/appdetails_570.json"), 570)!;

        app.IsFree.ShouldBeTrue();
        app.Price.ShouldBeNull();
        app.Description!.ShouldStartWith("Diariamente, milhões de jogadores");
    }

    [Fact]
    public void Unknown_app_is_null()
    {
        SteamStoreClient.ParseAppDetails(Fixtures.Read("steam/appdetails_not_found.json"), 999999999).ShouldBeNull();
        SteamStoreClient.ParseAppDetails("{}", 1).ShouldBeNull();
    }

    [Fact]
    public void Success_without_data_is_an_error()
    {
        Should.Throw<JsonException>(() => SteamStoreClient.ParseAppDetails("""{"1":{"success":true}}""", 1));
    }

    [Theory]
    [InlineData("""{"currency":"BRL","initial":19990,"final":9995,"discount_percent":50}""", 199.9, 99.95, 50)]
    [InlineData("""{"currency":"BRL","initial":"4699","final":"4699"}""", 46.99, 46.99, 0)]
    [InlineData("""{"currency":"BRL","initial":100,"final":100,"discount_percent":140}""", 1, 1, 100)]
    public void Prices_are_converted_from_cents(string priceOverview, double initial, double final, int discount)
    {
        using var document = JsonDocument.Parse($$"""{"price_overview":{{priceOverview}}}""");

        var price = SteamStoreClient.ParsePrice(document.RootElement)!;

        price.Initial.ShouldBe((decimal)initial);
        price.Final.ShouldBe((decimal)final);
        price.DiscountPercent.ShouldBe(discount);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"price_overview":{"initial":100,"final":100}}""")]
    [InlineData("""{"price_overview":{"currency":"BRL","final":100}}""")]
    [InlineData("""{"price_overview":null}""")]
    public void Incomplete_price_is_null(string data)
    {
        using var document = JsonDocument.Parse(data);

        SteamStoreClient.ParsePrice(document.RootElement).ShouldBeNull();
    }

    [Fact]
    public void Reviews_use_the_all_languages_summary_with_steam_label()
    {
        SteamStoreClient.ParseReviews(Fixtures.Read("steam/storebrowse_reviews_1245620.json"))
            .ShouldBe(new SteamReviewsDto("Muito positivas", 93, 843590));
    }

    [Theory]
    [InlineData("""{"response":{}}""")]
    [InlineData("""{"response":{"store_items":[]}}""")]
    [InlineData("""{"response":{"store_items":[{"id":1,"success":1}]}}""")]
    [InlineData("""{"response":{"store_items":[{"reviews":{"summary_filtered":{"review_count":0,"percent_positive":0,"review_score_label":"Sem análises"}}}]}}""")]
    [InlineData("""{"response":{"store_items":[{"reviews":{"summary_filtered":{"review_count":10,"percent_positive":90}}}]}}""")]
    public void Missing_reviews_are_null(string json)
    {
        SteamStoreClient.ParseReviews(json).ShouldBeNull();
    }

    [Fact]
    public void Current_players_parse_only_successful_results()
    {
        SteamStoreClient.ParseCurrentPlayers(Fixtures.Read("steam/current_players.json")).ShouldBe(16490);
        SteamStoreClient.ParseCurrentPlayers(Fixtures.Read("steam/current_players_not_found.json")).ShouldBeNull();
        SteamStoreClient.ParseCurrentPlayers("""{"response":{"result":1}}""").ShouldBeNull();
    }

    [Theory]
    [InlineData("Ação<br>Aventura &amp; <b>RPG</b>", "Ação Aventura & RPG")]
    [InlineData("  <p>  Texto   com\n\nespaços </p> ", "Texto com espaços")]
    [InlineData("&quot;Citação&quot;", "\"Citação\"")]
    [InlineData("<br/>", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void Html_is_stripped(string? html, string? expected)
    {
        SteamStoreClient.StripHtml(html).ShouldBe(expected);
    }

    [Fact]
    public async Task Requests_ask_for_brazilian_store_data()
    {
        var http = SteamBackends.Store();
        var client = Client(http);

        var app = await client.GetAppDetailsAsync(1245620, CancellationToken.None);
        var reviews = await client.GetReviewsAsync(1245620, CancellationToken.None);
        var players = await client.GetCurrentPlayersAsync(1245620, CancellationToken.None);

        app.ShouldNotBeNull();
        reviews.ShouldNotBeNull();
        players.ShouldBe(16490);
        var appRequest = http.Requests.Single(r => r.Path.EndsWith("/api/appdetails", StringComparison.Ordinal));
        appRequest.Uri.Host.ShouldBe("store.steampowered.com");
        appRequest.HasQuery("cc", "br").ShouldBeTrue();
        appRequest.HasQuery("l", "brazilian").ShouldBeTrue();
        var reviewsRequest = http.Requests.Single(r => r.Path.Contains("IStoreBrowseService", StringComparison.Ordinal));
        Uri.UnescapeDataString(reviewsRequest.Query).ShouldContain("\"include_reviews\":true");
        Uri.UnescapeDataString(reviewsRequest.Query).ShouldContain("\"country_code\":\"BR\"");
    }

    [Fact]
    public async Task Http_errors_throw_so_they_are_not_cached()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("{}", HttpStatusCode.TooManyRequests));

        await Should.ThrowAsync<HttpRequestException>(() => Client(http).GetCurrentPlayersAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task Throttle_fails_fast_when_the_budget_is_spent()
    {
        await using var throttle = new SteamThrottle();
        for (var i = 0; i < SteamThrottle.RequestsPerWindow; i++)
        {
            (await throttle.RunAsync(_ => Task.FromResult(i), CancellationToken.None)).ShouldBe(i);
        }

        await Should.ThrowAsync<HttpRequestException>(() => throttle.RunAsync(_ => Task.FromResult(0), CancellationToken.None));
    }
}
