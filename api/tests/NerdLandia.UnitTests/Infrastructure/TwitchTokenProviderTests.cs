using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NerdLandia.Application.Common;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class TwitchTokenProviderTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
    private int _issued;

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private (TwitchTokenProvider Provider, FakeHttpHandler Http) Create(int expiresIn = 3600)
    {
        var http = new FakeHttpHandler().On(
            r => r.Uri.AbsoluteUri == "https://id.twitch.tv/oauth2/token",
            _ => FakeHttpHandler.Json($$"""{"access_token":"token-{{Interlocked.Increment(ref _issued)}}","expires_in":{{expiresIn}},"token_type":"bearer"}"""));
        var options = Options.Create(new IgdbOptions { ClientId = "client", ClientSecret = "secret" });
        return (new TwitchTokenProvider(new SingleClientFactory(http), options, _clock, NullLogger<TwitchTokenProvider>.Instance), http);
    }

    [Fact]
    public async Task Requests_a_client_credentials_token_once_and_caches_it()
    {
        var (provider, http) = Create();

        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-1");
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-1");

        http.Requests.Count.ShouldBe(1);
        var request = http.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.Body.ShouldContain("grant_type=client_credentials");
        request.Body.ShouldContain("client_id=client");
        request.Body.ShouldContain("client_secret=secret");
    }

    [Fact]
    public async Task Refreshes_shortly_before_expiry()
    {
        var (provider, http) = Create(expiresIn: 3600);
        await provider.GetTokenAsync(CancellationToken.None);

        _clock.Advance(TimeSpan.FromMinutes(54));
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-1");

        _clock.Advance(TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(1)); // inside the 5-minute margin
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-2");
        http.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Short_lived_tokens_use_half_of_their_lifetime_as_margin()
    {
        var (provider, _) = Create(expiresIn: 120);
        await provider.GetTokenAsync(CancellationToken.None);

        _clock.Advance(TimeSpan.FromSeconds(59));
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-1");
        _clock.Advance(TimeSpan.FromSeconds(2));
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-2");
    }

    [Fact]
    public async Task Concurrent_callers_share_a_single_refresh()
    {
        var (provider, http) = Create();

        var tokens = await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(() => provider.GetTokenAsync(CancellationToken.None).AsTask())));

        tokens.Distinct().ShouldHaveSingleItem().ShouldBe("token-1");
        http.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Invalidate_forces_a_new_token_only_for_the_rejected_value()
    {
        var (provider, http) = Create();
        await provider.GetTokenAsync(CancellationToken.None);

        provider.Invalidate("some-other-token");
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-1");

        provider.Invalidate("token-1");
        (await provider.GetTokenAsync(CancellationToken.None)).ShouldBe("token-2");
        http.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Failures_surface_as_provider_exceptions()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("{}", HttpStatusCode.BadRequest));
        var provider = new TwitchTokenProvider(
            new SingleClientFactory(http),
            Options.Create(new IgdbOptions { ClientId = "c", ClientSecret = "s" }),
            _clock,
            NullLogger<TwitchTokenProvider>.Instance);

        var ex = await Should.ThrowAsync<CatalogProviderException>(() => provider.GetTokenAsync(CancellationToken.None).AsTask());
        ex.Provider.ShouldBe("IGDB");

        http.Down = true;
        await Should.ThrowAsync<CatalogProviderException>(() => provider.GetTokenAsync(CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task Invalid_payload_is_rejected()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("""{"access_token":"","expires_in":0}"""));
        var provider = new TwitchTokenProvider(
            new SingleClientFactory(http),
            Options.Create(new IgdbOptions { ClientId = "c", ClientSecret = "s" }),
            _clock,
            NullLogger<TwitchTokenProvider>.Instance);

        await Should.ThrowAsync<CatalogProviderException>(() => provider.GetTokenAsync(CancellationToken.None).AsTask());
    }
}
