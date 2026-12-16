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

public sealed class SteamImportRateLimitSettings
{
    public const string SectionName = "RateLimiting:SteamImport";

    /// <summary>Imports allowed per user and window (each one costs several Steam and IGDB calls).</summary>
    [Range(1, 10_000)]
    public int PermitLimit { get; set; } = 3;

    [Range(1, 3600)]
    public int WindowSeconds { get; set; } = 60;
}

public sealed class ProxySettings
{
    public const string SectionName = "Proxy";

    /// <summary>
    /// Trust X-Forwarded-For/Proto from the hosting proxies (off by default). Turn on when the API runs
    /// behind a reverse proxy, so rate limits see the real client IP instead of the proxy's.
    /// </summary>
    public bool TrustForwardedHeaders { get; set; }

    /// <summary>How many proxy hops to unwind (Vercel rewrite + Render load balancer = 2).</summary>
    [Range(1, 10)]
    public int ForwardLimit { get; set; } = 2;
}
