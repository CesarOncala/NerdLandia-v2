using System.ComponentModel.DataAnnotations;

namespace NerdLandia.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 signing key; at least 32 characters.</summary>
    [Required]
    [MinLength(32, ErrorMessage = "Jwt:Key must have at least 32 characters.")]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = "nerdlandia-api";

    [Required]
    public string Audience { get; set; } = "nerdlandia-web";

    [Range(5, 60 * 24 * 30)]
    public int AccessTokenMinutes { get; set; } = 60 * 24;
}
