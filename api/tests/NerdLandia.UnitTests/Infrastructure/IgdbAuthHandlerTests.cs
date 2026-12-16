using System.Net;
using Microsoft.Extensions.Options;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class IgdbAuthHandlerTests
{
    private sealed class CountingTokens : ITwitchTokenProvider
    {
        private int _version = 1;

        public List<string> Invalidated { get; } = [];

        public ValueTask<string> GetTokenAsync(CancellationToken cancellationToken) => ValueTask.FromResult($"t{_version}");

        public void Invalidate(string rejectedToken)
        {
            Invalidated.Add(rejectedToken);
            _version++;
        }
    }

    private static HttpClient Client(FakeHttpHandler backend, ITwitchTokenProvider tokens) =>
        new(new IgdbAuthHandler(tokens, Options.Create(new IgdbOptions { ClientId = "my-client" })) { InnerHandler = backend })
        {
            BaseAddress = new Uri("https://api.igdb.com/v4/"),
        };

    [Fact]
    public async Task Adds_client_id_and_bearer_token()
    {
        var backend = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("[]"));

        using var response = await Client(backend, new CountingTokens()).PostAsync("games", new StringContent("fields name;"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var request = backend.Requests.Single();
        request.ClientId.ShouldBe("my-client");
        request.BearerToken.ShouldBe("t1");
    }

    [Fact]
    public async Task Refreshes_token_and_retries_once_on_401()
    {
        var tokens = new CountingTokens();
        var backend = new FakeHttpHandler()
            .On(r => r.BearerToken == "t1", _ => FakeHttpHandler.Json("{}", HttpStatusCode.Unauthorized))
            .On(_ => true, _ => FakeHttpHandler.Json("[]"));

        using var response = await Client(backend, tokens).PostAsync("games", new StringContent("fields name;"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        tokens.Invalidated.ShouldBe(["t1"]);
        backend.Requests.Select(r => r.BearerToken).ShouldBe(["t1", "t2"]);
    }
}
