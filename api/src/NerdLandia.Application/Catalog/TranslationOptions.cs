using System.ComponentModel.DataAnnotations;

namespace NerdLandia.Application.Catalog;

public sealed class TranslationOptions
{
    public const string SectionName = "Translation";
    public const string GoogleGtx = "GoogleGtx";

    /// <summary>Translate English catalog texts (IGDB synopses/genres, TMDb English fallbacks).</summary>
    public bool Enabled { get; set; } = true;

    [AllowedValues(GoogleGtx)]
    public string Provider { get; set; } = GoogleGtx;

    /// <summary>ISO 639-1 target language.</summary>
    [Required]
    [RegularExpression("^[a-z]{2}$")]
    public string TargetLanguage { get; set; } = "pt";

    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromDays(30);
}
