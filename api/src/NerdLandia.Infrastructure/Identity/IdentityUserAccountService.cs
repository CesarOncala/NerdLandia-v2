using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;
using NerdLandia.Application.Users;

namespace NerdLandia.Infrastructure.Identity;

internal sealed class IdentityUserAccountService(UserManager<AppUser> users, TimeProvider clock) : IUserAccountService
{
    public async Task<UserDto> CreateAsync(string displayName, string email, string password, CancellationToken cancellationToken)
    {
        if (await users.FindByEmailAsync(email) is not null)
        {
            throw EmailTaken();
        }

        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };

        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                throw EmailTaken();
            }

            var errors = result.Errors
                .GroupBy(e => e.Code.StartsWith("Password", StringComparison.Ordinal) ? "password" : "email")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new RequestValidationException(errors);
        }

        return user.ToDto();
    }

    public async Task<UserDto?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return null;
        }

        if (await users.GetAccessFailedCountAsync(user) > 0)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        return user.ToDto();
    }

    public async Task<UserDto?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user?.ToDto();
    }

    public async Task<UserDto?> UpdateProfileAsync(Guid userId, string displayName, string? avatarUrl, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        user.DisplayName = displayName;
        user.AvatarUrl = avatarUrl;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["displayName"] = [.. result.Errors.Select(e => e.Description)],
            });
        }

        return user.ToDto();
    }

    public async Task<bool> SetSteamIdAsync(Guid userId, string steamId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        if (user.SteamId != steamId)
        {
            user.SteamId = steamId;
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Could not save the Steam id: {string.Join("; ", result.Errors.Select(e => e.Code))}");
            }
        }

        return true;
    }

    private static ConflictException EmailTaken() => new("email_taken", "Este e-mail já está cadastrado.");
}
