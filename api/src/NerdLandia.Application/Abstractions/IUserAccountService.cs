using NerdLandia.Application.Users;

namespace NerdLandia.Application.Abstractions;

/// <summary>Port over the identity store (ASP.NET Core Identity in Infrastructure).</summary>
public interface IUserAccountService
{
    /// <exception cref="Common.ConflictException">E-mail already registered.</exception>
    Task<UserDto> CreateAsync(string displayName, string email, string password, CancellationToken cancellationToken);

    /// <returns>The user, or <c>null</c> if the e-mail/password pair is invalid or the account is locked out.</returns>
    Task<UserDto?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    Task<UserDto?> FindAsync(Guid userId, CancellationToken cancellationToken);

    Task<UserDto?> UpdateProfileAsync(Guid userId, string displayName, string? avatarUrl, CancellationToken cancellationToken);

    /// <summary>Remembers the SteamID64 used by the user's last Steam import.</summary>
    /// <returns><c>false</c> when the user does not exist.</returns>
    Task<bool> SetSteamIdAsync(Guid userId, string steamId, CancellationToken cancellationToken);
}

public interface IAccessTokenIssuer
{
    AccessToken Issue(UserDto user);
}
