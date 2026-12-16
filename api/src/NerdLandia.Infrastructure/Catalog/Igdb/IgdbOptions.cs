using System.ComponentModel.DataAnnotations;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

public sealed class IgdbOptions
{
    public const string SectionName = "Igdb";

    /// <summary>Twitch application Client ID (also sent to IGDB as the <c>Client-ID</c> header).</summary>
    [Required(ErrorMessage = "Igdb:ClientId is required. Use dotnet user-secrets or the IGDB__CLIENTID environment variable.")]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Igdb:ClientSecret is required. Use dotnet user-secrets or the IGDB__CLIENTSECRET environment variable.")]
    public string ClientSecret { get; set; } = string.Empty;

    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://api.igdb.com/v4/";

    [Required]
    [Url]
    public string TokenUrl { get; set; } = "https://id.twitch.tv/oauth2/token";

    [Required]
    [Url]
    public string ImageBaseUrl { get; set; } = "https://images.igdb.com/igdb/image/upload/";

    /// <summary>
    /// IGDB popularity type used for "trending" games. 3 = "Playing" (IGDB users currently playing);
    /// it gives a recognisable, frequently refreshed ranking. 1 = "Visits" is noisier.
    /// </summary>
    [Range(1, 100)]
    public int TrendingPopularityType { get; set; } = 3;
}
