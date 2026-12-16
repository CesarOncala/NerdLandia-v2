using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using NerdLandia.Api.Endpoints;
using NerdLandia.Api.Infrastructure;
using NerdLandia.Application;
using NerdLandia.Infrastructure;
using NerdLandia.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddAuthorization();

builder.Services.AddOptions<ProxySettings>()
    .BindConfiguration(ProxySettings.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ForwardedHeadersOptions>()
    .Configure<IOptions<ProxySettings>>((options, proxy) =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = proxy.Value.ForwardLimit;

        // Hosted proxies have no fixed IPs to allow-list; only enabled by configuration on such hosts.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(corsSettings.AllowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Location", "Retry-After")));

builder.Services.AddOptions<AuthRateLimitSettings>()
    .BindConfiguration(AuthRateLimitSettings.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<SteamImportRateLimitSettings>()
    .BindConfiguration(SteamImportRateLimitSettings.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.RateLimitPolicy, context =>
    {
        var settings = context.RequestServices.GetRequiredService<IOptions<AuthRateLimitSettings>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = settings.PermitLimit,
                Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                QueueLimit = 0,
            });
    });
    options.AddPolicy(SteamEndpoints.ImportRateLimitPolicy, context =>
    {
        var settings = context.RequestServices.GetRequiredService<IOptions<SteamImportRateLimitSettings>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = settings.PermitLimit,
                Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                QueueLimit = 0,
            });
    });
    options.OnRejected = async (context, ct) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Muitas tentativas",
                Detail = context.HttpContext.Request.Path.StartsWithSegments("/api/me/steam", StringComparison.OrdinalIgnoreCase)
                    ? "Muitas importações da Steam em pouco tempo. Aguarde um minuto e tente novamente."
                    : "Muitas requisições de autenticação. Aguarde um pouco e tente novamente.",
            },
        });
    };
});

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecurityTransformer>();
    options.AddOperationTransformer<BearerSecurityTransformer>();
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "NerdLândia API";
        document.Info.Version = "v1";
        document.Info.Description = "Listas de filmes, séries/animes e jogos com dados do TMDb, do IGDB e da Steam. Desenvolvido por César Henrique Alves Oncala.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>($"{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.MigrateOnStartup)}"))
{
    await DatabaseMigrator.MigrateAsync(app.Services);
}

if (app.Services.GetRequiredService<IOptions<ProxySettings>>().Value.TrustForwardedHeaders)
{
    app.UseForwardedHeaders();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("NerdLândia API"));
}

app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponseWriter.WriteAsync });
app.MapAuthEndpoints();
app.MapCatalogEndpoints();
app.MapListEndpoints();
app.MapSteamEndpoints();

await app.RunAsync();
