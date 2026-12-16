using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;
using NerdLandia.Application.Users;
using NerdLandia.Infrastructure.Auth;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Infrastructure.Catalog.Tmdb;
using NerdLandia.Infrastructure.Http;
using NerdLandia.Infrastructure.Identity;
using NerdLandia.Infrastructure.Persistence;
using NerdLandia.Infrastructure.Steam;
using NerdLandia.Infrastructure.Translation;

namespace NerdLandia.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddPersistence(services, configuration);
        AddIdentityAndJwt(services);
        AddCatalogProviders(services);
        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("ConnectionStrings:Default is not configured.");
            }

            options.UseNpgsql(PostgresConnectionString.Normalize(connectionString), npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"));
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
    }

    private static void AddIdentityAndJwt(IServiceCollection services)
    {
        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty; // user name = e-mail
                options.Password.RequiredLength = UserRules.PasswordMin;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IUserAccountService, IdentityUserAccountService>();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearerOptions>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    }

    private static void AddCatalogProviders(IServiceCollection services)
    {
        services.AddOptions<CatalogCacheOptions>().BindConfiguration(CatalogCacheOptions.SectionName);
        services.AddOptions<TmdbOptions>().BindConfiguration(TmdbOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<IgdbOptions>().BindConfiguration(IgdbOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();

        services.AddHybridCache(options =>
        {
            options.MaximumPayloadBytes = 4 * 1024 * 1024;
            options.DefaultEntryOptions = new() { Expiration = TimeSpan.FromMinutes(10), LocalCacheExpiration = TimeSpan.FromMinutes(10) };
        });

        services.AddHttpClient<TmdbClient>((sp, http) =>
                http.BaseAddress = new Uri(sp.GetRequiredService<IOptions<TmdbOptions>>().Value.BaseUrl))
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddStandardResilienceHandler(ConfigureResilience);

        services.AddSingleton<ITwitchTokenProvider, TwitchTokenProvider>();
        services.AddHttpClient(TwitchTokenProvider.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddStandardResilienceHandler(ConfigureResilience);

        services.AddTransient<IgdbAuthHandler>();
        services.AddHttpClient<IgdbClient>((sp, http) =>
                http.BaseAddress = new Uri(sp.GetRequiredService<IOptions<IgdbOptions>>().Value.BaseUrl))
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddHttpMessageHandler<IgdbAuthHandler>()
            .AddStandardResilienceHandler(ConfigureResilience);

        services.AddScoped<ICatalogProvider, TmdbCatalogProvider>();
        services.AddScoped<ICatalogProvider, IgdbCatalogProvider>();

        AddTranslation(services);
        AddSteam(services);
    }

    private static void AddSteam(IServiceCollection services)
    {
        services.AddOptions<SteamOptions>().BindConfiguration(SteamOptions.SectionName);
        services.AddSingleton<SteamThrottle>();

        services.AddHttpClient<ISteamStore, SteamStoreClient>()
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddStandardResilienceHandler(ConfigureSteamStoreResilience);

        services.AddHttpClient<ISteamWebApi, SteamWebApiClient>()
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddStandardResilienceHandler(ConfigureResilience);

        services.AddScoped<ISteamCatalogLookup, IgdbSteamLookup>();
    }

    /// <summary>Store data only decorates the details page: ~4 s per attempt, one retry, 6 s overall.</summary>
    internal static void ConfigureSteamStoreResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(4);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(6);
        options.Retry.MaxRetryAttempts = 1;
        options.Retry.Delay = TimeSpan.FromMilliseconds(200);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
    }

    private static void AddTranslation(IServiceCollection services)
    {
        services.AddOptions<TranslationOptions>()
            .BindConfiguration(TranslationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<TranslationThrottle>();
        services.AddHttpClient<ITextTranslator, GoogleTranslateClient>(http => http.BaseAddress = new Uri(GoogleTranslateClient.BaseUrl))
            .ConfigurePrimaryHttpMessageHandler(Ipv4FirstConnector.CreateHandler)
            .AddStandardResilienceHandler(ConfigureTranslationResilience);
    }

    /// <summary>Translation is best effort: ~5 s per attempt, one retry, 8 s overall.</summary>
    internal static void ConfigureTranslationResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(8);
        options.Retry.MaxRetryAttempts = 1;
        options.Retry.Delay = TimeSpan.FromMilliseconds(300);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
    }

    /// <summary>~10 s per attempt, 2 retries with backoff, 25 s overall, circuit breaker per client.</summary>
    internal static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(25);
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromMilliseconds(500);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
    }
}
