using NerdLandia.Application.Lists;

namespace NerdLandia.Application.Users;

/// <param name="SteamId">SteamID64 used by the last Steam import, or null.</param>
public sealed record UserDto(Guid Id, string DisplayName, string Email, string? AvatarUrl, DateTime CreatedAt, string? SteamId = null);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public sealed record RegisterRequest(string? DisplayName, string? Email, string? Password);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record UpdateProfileRequest(string? DisplayName, string? AvatarUrl);

public sealed record GenreCount(string Name, int Count);

public sealed record UserStatsDto(
    int TotalItems,
    IReadOnlyDictionary<string, int> ByStatus,
    IReadOnlyDictionary<string, int> ByType,
    IReadOnlyList<GenreCount> TopGenres,
    double? AverageRating,
    IReadOnlyList<ListItemDto> RecentlyUpdated);
