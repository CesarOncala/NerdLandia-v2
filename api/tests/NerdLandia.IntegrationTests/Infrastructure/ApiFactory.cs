using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.IntegrationTests.Infrastructure;

public sealed class ApiFactory(string connectionString, string environment) : WebApplicationFactory<Program>
{
    private FakeHttpHandler? _steamWebApi;

    public FakeHttpHandler Tmdb { get; } = CatalogBackends.Tmdb();

    public FakeHttpHandler Igdb { get; } = CatalogBackends.Igdb();

    public FakeHttpHandler Twitch { get; } = CatalogBackends.Twitch();

    public FakeHttpHandler Translate { get; } = CatalogBackends.Translate();

    public FakeHttpHandler SteamStore { get; } = SteamBackends.Store();

    /// <summary>SteamID64 → GetOwnedGames payload served by <see cref="SteamWebApi"/>.</summary>
    public Dictionary<string, string> SteamOwnedGames { get; } = SteamBackends.DefaultOwnedGames();

    public FakeHttpHandler SteamWebApi => _steamWebApi ??= SteamBackends.WebApi(SteamOwnedGames);

    /// <summary>Null = import not configured (503 steam_not_configured).</summary>
    public string? SteamApiKey { get; set; } = "fake-steam-key";

    public int SteamImportPermitLimit { get; set; } = 10_000;

    public int AuthPermitLimit { get; set; } = 10_000;

    public bool TrustForwardedHeaders { get; set; }

    public bool TranslationEnabled { get; set; } = true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["Jwt:Key"] = "integration-tests-signing-key-0123456789abcdef",
            ["Tmdb:ApiKey"] = "fake-tmdb-key",
            ["Igdb:ClientId"] = "fake-client-id",
            ["Igdb:ClientSecret"] = "fake-client-secret",
            ["Translation:Enabled"] = TranslationEnabled ? "true" : "false",
            ["RateLimiting:Auth:PermitLimit"] = AuthPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["RateLimiting:SteamImport:PermitLimit"] = SteamImportPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Steam:ApiKey"] = SteamApiKey ?? string.Empty,
            ["Steam:ImportBatchDelay"] = "00:00:00",
            ["Proxy:TrustForwardedHeaders"] = TrustForwardedHeaders ? "true" : "false",
        }));

        builder.ConfigureTestServices(services =>
        {
            UseFakeBackend(services, "TmdbClient", Tmdb);
            UseFakeBackend(services, "IgdbClient", Igdb);
            UseFakeBackend(services, TwitchTokenProvider.HttpClientName, Twitch);
            UseFakeBackend(services, "ITextTranslator", Translate);
            UseFakeBackend(services, "ISteamStore", SteamStore);
            UseFakeBackend(services, "ISteamWebApi", SteamWebApi);

            // Keep failure scenarios fast: one immediate retry, no circuit breaking between tests.
            services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
            {
                options.Retry.MaxRetryAttempts = 1;
                options.Retry.Delay = TimeSpan.Zero;
                options.CircuitBreaker.MinimumThroughput = 10_000;
            });
        });
    }

    private static void UseFakeBackend(IServiceCollection services, string clientName, FakeHttpHandler handler) =>
        services.Configure<HttpClientFactoryOptions>(clientName, options =>
            options.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = handler));
}
