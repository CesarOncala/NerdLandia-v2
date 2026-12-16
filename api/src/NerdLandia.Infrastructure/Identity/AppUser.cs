using Microsoft.AspNetCore.Identity;
using NerdLandia.Application.Users;

namespace NerdLandia.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>SteamID64 resolved by the last Steam import (public data only).</summary>
    public string? SteamId { get; set; }

    public UserDto ToDto() => new(Id, DisplayName, Email ?? string.Empty, AvatarUrl, CreatedAt, SteamId);
}
