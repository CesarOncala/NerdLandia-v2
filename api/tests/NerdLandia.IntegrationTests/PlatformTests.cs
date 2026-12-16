using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

public class PlatformTests(ApiFixture fixture)
{
    [Fact]
    public async Task Health_reports_api_and_database()
    {
        using var response = await fixture.Api.CreateClient().GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.JsonAsync();
        body["status"]!.GetValue<string>().ShouldBe("Healthy");
        body["checks"]![0]!["name"]!.GetValue<string>().ShouldBe("database");
    }

    [Fact]
    public async Task Auth_endpoints_are_rate_limited()
    {
        var factory = fixture.CreateFactory(f => f.AuthPermitLimit = 3);
        var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            using var allowed = await client.PostAsJsonAsync("/api/auth/login", new { email = "x@example.com", password = "wrong-pass1" });
            allowed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using var limited = await client.PostAsJsonAsync("/api/auth/login", new { email = "x@example.com", password = "wrong-pass1" });

        limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        limited.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await client.GetAsync("/api/catalog/trending?type=game")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Behind_trusted_proxies_rate_limits_apply_per_real_client_ip()
    {
        var factory = fixture.CreateFactory(f =>
        {
            f.AuthPermitLimit = 1;
            f.TrustForwardedHeaders = true;
        });
        var client = factory.CreateClient();

        // "client, edge proxy" as sent by Vercel and then Render: two hops are unwound.
        (await LoginFrom(client, "203.0.113.10, 10.0.0.1")).ShouldBe(HttpStatusCode.Unauthorized);
        (await LoginFrom(client, "203.0.113.20, 10.0.0.1")).ShouldBe(HttpStatusCode.Unauthorized);
        (await LoginFrom(client, "203.0.113.10, 10.0.0.1")).ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Forwarded_headers_are_ignored_unless_trusted()
    {
        var factory = fixture.CreateFactory(f => f.AuthPermitLimit = 1);
        var client = factory.CreateClient();

        (await LoginFrom(client, "203.0.113.10, 10.0.0.1")).ShouldBe(HttpStatusCode.Unauthorized);
        (await LoginFrom(client, "203.0.113.20, 10.0.0.1")).ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private static async Task<HttpStatusCode> LoginFrom(HttpClient client, string forwardedFor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "x@example.com", password = "wrong-pass1" }),
        };
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    [Fact]
    public async Task Cors_allows_the_angular_dev_server()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/lists");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        using var response = await fixture.Api.CreateClient().SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe(["http://localhost:4200"]);
    }

    [Fact]
    public async Task OpenApi_document_is_served_in_development()
    {
        var factory = fixture.CreateFactory(environment: "Development");

        var document = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/openapi/v1.json"))!;

        document["info"]!["title"]!.GetValue<string>().ShouldBe("NerdLândia API");
        document["paths"]!.AsObject().ContainsKey("/api/lists/{listId}/items/{itemId}").ShouldBeTrue();
        document["components"]!["securitySchemes"]!["Bearer"].ShouldNotBeNull();
        (await factory.CreateClient().GetAsync("/scalar/v1")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApi_is_not_exposed_outside_development()
    {
        (await fixture.Api.CreateClient().GetAsync("/openapi/v1.json")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
