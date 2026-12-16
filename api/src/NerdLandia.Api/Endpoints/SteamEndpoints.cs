using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using NerdLandia.Api.Infrastructure;
using NerdLandia.Application.Steam;

namespace NerdLandia.Api.Endpoints;

internal static class SteamEndpoints
{
    public const string ImportRateLimitPolicy = "steam-import";

    public static IEndpointRouteBuilder MapSteamEndpoints(this IEndpointRouteBuilder app)
    {
        var steam = app.MapGroup("/api/me/steam").WithTags("Steam").RequireAuthorization();

        steam.MapPost("/import", async Task<Ok<SteamImportResult>> (SteamImportRequest request, ClaimsPrincipal user, ISteamImportService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ImportAsync(user.GetUserId(), request, ct)))
            .RequireRateLimiting(ImportRateLimitPolicy)
            .WithName("ImportSteamLibrary")
            .WithSummary("Importa a biblioteca pública da Steam para a lista \"Biblioteca Steam\"")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
