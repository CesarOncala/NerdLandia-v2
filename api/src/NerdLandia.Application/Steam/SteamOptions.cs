namespace NerdLandia.Application.Steam;

/// <summary>Steam integration settings (section <c>Steam</c>).</summary>
public sealed class SteamOptions
{
    public const string SectionName = "Steam";

    /// <summary>
    /// Steam Web API key, only needed for the library import (store data is public). Never commit it:
    /// use user-secrets or the <c>Steam__ApiKey</c> environment variable.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>Store country (prices in BRL).</summary>
    public string CountryCode { get; set; } = "br";

    /// <summary>Store language for descriptions and review labels.</summary>
    public string Language { get; set; } = "brazilian";

    public TimeSpan StoreCacheDuration { get; set; } = TimeSpan.FromHours(6);

    public TimeSpan PlayersCacheDuration { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Steam app ids per IGDB lookup during the import.</summary>
    public int ImportBatchSize { get; set; } = 200;

    /// <summary>Pause between IGDB lookups during the import (IGDB allows 4 requests/s).</summary>
    public TimeSpan ImportBatchDelay { get; set; } = TimeSpan.FromMilliseconds(300);

    public bool IsImportConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
