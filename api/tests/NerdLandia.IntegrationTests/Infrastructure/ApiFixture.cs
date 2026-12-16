using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NerdLandia.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace NerdLandia.IntegrationTests.Infrastructure;

/// <summary>
/// One PostgreSQL container (Testcontainers) for the whole run, plus a default API host whose
/// TMDb/IGDB/Twitch HTTP backends are in-memory fakes. Tests isolate themselves by registering fresh users.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("nerdlandia_tests")
        .Build();

    private readonly List<ApiFactory> _factories = [];

    public ApiFactory Api { get; private set; } = null!;

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        Api = CreateFactory();
        _ = Api.Server; // boot once: applies migrations
    }

    /// <summary>A separate host (own fakes and cache) sharing the same database.</summary>
    public ApiFactory CreateFactory(Action<ApiFactory>? customize = null, string environment = "Testing")
    {
        var factory = new ApiFactory(ConnectionString, environment);
        customize?.Invoke(factory);
        _factories.Add(factory);
        return factory;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var factory in _factories)
        {
            await factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }
}

public sealed record TestUser(HttpClient Client, string Token, string Id, string Email, string Password);

public static class TestUsers
{
    public const string Password = "senha1234";

    public static async Task<TestUser> RegisterAsync(this ApiFactory factory, string? displayName = null)
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { displayName = displayName ?? "Tester", email, password = Password });
        response.EnsureSuccessStatusCode();
        var body = (await response.Content.ReadFromJsonAsync<JsonObject>())!;
        var token = body["accessToken"]!.GetValue<string>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return new TestUser(client, token, body["user"]!["id"]!.GetValue<string>(), email, Password);
    }

    public static async Task<JsonNode> JsonAsync(this HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

    public static async Task<string> CreateListAsync(this TestUser user, string name, string? description = null)
    {
        using var response = await user.Client.PostAsJsonAsync("/api/lists", new { name, description });
        response.EnsureSuccessStatusCode();
        return (await response.JsonAsync())["id"]!.GetValue<string>();
    }

    public static async Task<string> FavoritesIdAsync(this TestUser user)
    {
        var lists = (await user.Client.GetFromJsonAsync<JsonArray>("/api/lists"))!;
        return lists.Single(l => l!["kind"]!.GetValue<string>() == "favorites")!["id"]!.GetValue<string>();
    }

    public static async Task<JsonNode> AddItemAsync(this TestUser user, string listId, string catalogId, string? status = null)
    {
        using var response = await user.Client.PostAsJsonAsync($"/api/lists/{listId}/items", new { catalogId, status });
        response.EnsureSuccessStatusCode();
        return await response.JsonAsync();
    }
}
