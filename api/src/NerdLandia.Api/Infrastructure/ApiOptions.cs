using System.ComponentModel.DataAnnotations;

namespace NerdLandia.Api.Infrastructure;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = ["http://localhost:4200"];
}

public sealed class AuthRateLimitSettings
{
    public const string SectionName = "RateLimiting:Auth";

    /// <summary>Requests allowed per client IP and window on /api/auth/*.</summary>
    [Range(1, 10_000)]
    public int PermitLimit { get; set; } = 10;

    [Range(1, 3600)]
    public int WindowSeconds { get; set; } = 60;
}
