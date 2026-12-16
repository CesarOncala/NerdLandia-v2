using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using NerdLandia.Api.Infrastructure;
using NerdLandia.Application.Users;

namespace NerdLandia.Api.Endpoints;

internal static class AuthEndpoints
{
    public const string RateLimitPolicy = "auth";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Autenticação").RequireRateLimiting(RateLimitPolicy);

        auth.MapPost("/register", async Task<Created<AuthResponse>> (RegisterRequest request, IAuthService service, CancellationToken ct) =>
            {
                var response = await service.RegisterAsync(request, ct);
                return TypedResults.Created("/api/me", response);
            })
            .WithName("Register")
            .WithSummary("Cria a conta e a lista Favoritos")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/login", async Task<Ok<AuthResponse>> (LoginRequest request, IAuthService service, CancellationToken ct) =>
                TypedResults.Ok(await service.LoginAsync(request, ct)))
            .WithName("Login")
            .WithSummary("Autentica com e-mail e senha")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var me = app.MapGroup("/api/me").WithTags("Perfil").RequireAuthorization();

        me.MapGet("/", async Task<Ok<UserDto>> (ClaimsPrincipal user, IProfileService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(user.GetUserId(), ct)))
            .WithName("GetMe")
            .WithSummary("Usuário autenticado");

        me.MapPut("/", async Task<Ok<UserDto>> (UpdateProfileRequest request, ClaimsPrincipal user, IProfileService service, CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateAsync(user.GetUserId(), request, ct)))
            .WithName("UpdateMe")
            .WithSummary("Atualiza nome e avatar")
            .ProducesValidationProblem();

        me.MapGet("/stats", async Task<Ok<UserStatsDto>> (ClaimsPrincipal user, IProfileService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetStatsAsync(user.GetUserId(), ct)))
            .WithName("GetMyStats")
            .WithSummary("Estatísticas das listas do usuário");

        return app;
    }
}
