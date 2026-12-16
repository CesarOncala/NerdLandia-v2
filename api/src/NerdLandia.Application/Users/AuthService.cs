using FluentValidation;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Users;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

public sealed class AuthService(
    IUserAccountService accounts,
    IAccessTokenIssuer tokens,
    IAppDbContext db,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    TimeProvider clock) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        // The user and their "Favoritos" list are created atomically.
        var user = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                var created = await accounts.CreateAsync(request.DisplayName!.Trim(), request.Email!.Trim(), request.Password!, ct);
                db.Lists.Add(UserList.CreateFavorites(created.Id, clock.GetUtcNow().UtcDateTime));
                await db.SaveChangesAsync(ct);
                return created;
            },
            cancellationToken);

        return Respond(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await accounts.ValidateCredentialsAsync(request.Email!.Trim(), request.Password!, cancellationToken)
            ?? throw new UnauthorizedException("E-mail ou senha inválidos.");
        return Respond(user);
    }

    private AuthResponse Respond(UserDto user)
    {
        var token = tokens.Issue(user);
        return new AuthResponse(token.Token, token.ExpiresAt, user);
    }
}
