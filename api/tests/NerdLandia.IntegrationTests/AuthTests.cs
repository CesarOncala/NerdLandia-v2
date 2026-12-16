using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;

namespace NerdLandia.IntegrationTests;

public class AuthTests(ApiFixture fixture)
{
    private readonly HttpClient _anonymous = fixture.Api.CreateClient();

    [Fact]
    public async Task Register_returns_token_user_and_creates_favorites()
    {
        var email = $"new-{Guid.NewGuid():N}@example.com";

        using var response = await _anonymous.PostAsJsonAsync("/api/auth/register", new { displayName = "  César  ", email, password = "senha1234" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.ToString().ShouldBe("/api/me");
        var body = await response.JsonAsync();
        body["accessToken"]!.GetValue<string>().Split('.').Length.ShouldBe(3);
        DateTime.Parse(body["expiresAt"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture).ShouldBeGreaterThan(DateTime.UtcNow);
        body["expiresAt"]!.GetValue<string>().ShouldEndWith("Z");
        var user = body["user"]!;
        user["displayName"]!.GetValue<string>().ShouldBe("César");
        user["email"]!.GetValue<string>().ShouldBe(email);
        user["avatarUrl"].ShouldBeNull();
        user["createdAt"]!.GetValue<string>().ShouldEndWith("Z");

        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body["accessToken"]!.GetValue<string>());
        var lists = (await client.GetFromJsonAsync<JsonArray>("/api/lists"))!;
        var favorites = lists.ShouldHaveSingleItem()!;
        favorites["name"]!.GetValue<string>().ShouldBe("Favoritos");
        favorites["kind"]!.GetValue<string>().ShouldBe("favorites");
        favorites["itemCount"]!.GetValue<int>().ShouldBe(0);
    }

    [Fact]
    public async Task Register_with_existing_email_returns_409_regardless_of_case()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await _anonymous.PostAsJsonAsync("/api/auth/register", new { displayName = "Outro", email = user.Email.ToUpperInvariant(), password = "senha1234" });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await response.JsonAsync())["code"]!.GetValue<string>().ShouldBe("email_taken");
    }

    [Fact]
    public async Task Register_validation_errors_return_400_problem_details()
    {
        using var response = await _anonymous.PostAsJsonAsync("/api/auth/register", new { displayName = "C", email = "nope", password = "abcdefgh" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await response.JsonAsync();
        problem["status"]!.GetValue<int>().ShouldBe(400);
        var errors = problem["errors"]!.AsObject();
        errors.Select(e => e.Key).ShouldBe(["displayName", "email", "password"], ignoreOrder: true);
        errors["password"]!.AsArray().Select(e => e!.GetValue<string>()).ShouldContain("A senha deve conter pelo menos um número.");
    }

    [Fact]
    public async Task Login_returns_token_for_valid_credentials()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await _anonymous.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.JsonAsync();
        body["user"]!["id"]!.GetValue<string>().ShouldBe(user.Id);
        body["accessToken"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Login_with_bad_credentials_returns_401(bool knownEmail)
    {
        var email = knownEmail ? (await fixture.Api.RegisterAsync()).Email : "ghost@example.com";

        using var response = await _anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-pass1" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Login_requires_fields()
    {
        using var response = await _anonymous.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Account_is_locked_after_repeated_failures()
    {
        var user = await fixture.Api.RegisterAsync();
        for (var i = 0; i < 5; i++)
        {
            using var failed = await _anonymous.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "wrong-pass1" });
        }

        using var response = await _anonymous.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_returns_the_current_user()
    {
        var user = await fixture.Api.RegisterAsync("Leitor");

        var me = (await user.Client.GetFromJsonAsync<JsonObject>("/api/me"))!;

        me["id"]!.GetValue<string>().ShouldBe(user.Id);
        me["displayName"]!.GetValue<string>().ShouldBe("Leitor");
        me["email"]!.GetValue<string>().ShouldBe(user.Email);
    }

    [Fact]
    public async Task Me_can_be_updated()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await user.Client.PutAsJsonAsync("/api/me", new { displayName = "Novo Nome", avatarUrl = "https://cdn.example.com/a.png" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = await response.JsonAsync();
        me["displayName"]!.GetValue<string>().ShouldBe("Novo Nome");
        me["avatarUrl"]!.GetValue<string>().ShouldBe("https://cdn.example.com/a.png");
        (await user.Client.GetFromJsonAsync<JsonObject>("/api/me"))!["displayName"]!.GetValue<string>().ShouldBe("Novo Nome");
    }

    [Fact]
    public async Task Me_update_validates_input()
    {
        var user = await fixture.Api.RegisterAsync();

        using var response = await user.Client.PutAsJsonAsync("/api/me", new { displayName = "X", avatarUrl = "javascript:alert(1)" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.JsonAsync())["errors"]!.AsObject();
        errors.ContainsKey("displayName").ShouldBeTrue();
        errors.ContainsKey("avatarUrl").ShouldBeTrue();
    }

    [Theory]
    [InlineData("GET", "/api/me")]
    [InlineData("PUT", "/api/me")]
    [InlineData("GET", "/api/me/stats")]
    [InlineData("GET", "/api/lists")]
    [InlineData("POST", "/api/lists")]
    [InlineData("GET", "/api/lists/0195f5d0-0000-7000-8000-000000000000")]
    [InlineData("DELETE", "/api/lists/0195f5d0-0000-7000-8000-000000000000")]
    [InlineData("GET", "/api/catalog/movie/155/membership")]
    public async Task Protected_endpoints_require_authentication(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method is "PUT" or "POST" ? new StringContent("{}", Encoding.UTF8, "application/json") : null,
        };

        using var response = await _anonymous.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Invalid_token_is_rejected()
    {
        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.token");

        using var response = await client.GetAsync("/api/me");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Malformed_json_returns_400_problem_details()
    {
        using var response = await _anonymous.PostAsync("/api/auth/login", new StringContent("{ not json", Encoding.UTF8, "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }
}
