using System.ComponentModel.DataAnnotations;

namespace NerdLandia.Infrastructure.Catalog.Tmdb;

public sealed class TmdbOptions
{
    public const string SectionName = "Tmdb";

    /// <summary>TMDb v3 API key (sent as the <c>api_key</c> query parameter).</summary>
    [Required(ErrorMessage = "Tmdb:ApiKey is required. Use dotnet user-secrets or the TMDB__APIKEY environment variable.")]
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://api.themoviedb.org/3/";

    [Required]
    [Url]
    public string ImageBaseUrl { get; set; } = "https://image.tmdb.org/t/p/";

    [Required]
    public string Language { get; set; } = "pt-BR";

    [Required]
    public string FallbackLanguage { get; set; } = "en-US";
}
