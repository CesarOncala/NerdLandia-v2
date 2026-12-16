using System.Globalization;
using System.Text.RegularExpressions;

namespace NerdLandia.Application.Steam;

/// <summary>Small pure helpers shared by the Steam services.</summary>
public static partial class SteamText
{
    private static readonly HashSet<string> PortugueseWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "de", "do", "da", "dos", "das", "em", "no", "na", "nos", "nas", "um", "uma", "uns", "umas", "para", "com",
        "não", "seu", "sua", "seus", "suas", "você", "pelo", "pela", "ao", "aos", "às", "como", "mais", "mundo", "jogo", "é", "e", "o", "os", "as",
    };

    private static readonly HashSet<string> EnglishWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "of", "and", "to", "in", "is", "you", "your", "with", "for", "on", "an", "a", "it", "this", "that", "as", "be", "are", "from", "game", "world",
    };

    public static string StoreUrl(long appId) =>
        string.Create(CultureInfo.InvariantCulture, $"https://store.steampowered.com/app/{appId}/");

    /// <summary>Extracts the app id from a Steam store URL (<c>store.steampowered.com/app/&lt;id&gt;</c>).</summary>
    public static long? AppIdFromStoreUrl(string? url)
    {
        if (url is null || StoreAppUrl().Match(url) is not { Success: true } match)
        {
            return null;
        }

        return long.TryParse(match.Groups["id"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }

    /// <summary>
    /// Heuristic language check for Steam descriptions: Steam falls back to English when a game has no pt-BR text,
    /// so it is enough to tell Portuguese from English by counting common short words.
    /// </summary>
    public static bool LooksPortuguese(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var words = Words().Matches(text).Select(m => m.Value).ToList();
        var portuguese = words.Count(PortugueseWords.Contains);
        var english = words.Count(EnglishWords.Contains);
        var accents = text.Count(c => "ãõçáéíóúâêôà".Contains(char.ToLowerInvariant(c), StringComparison.Ordinal));
        return portuguese + accents > english && portuguese + accents >= 2;
    }

    [GeneratedRegex(@"^https?://store\.steampowered\.com/app/(?<id>[0-9]{1,10})(?:[/?#].*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex StoreAppUrl();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Words();
}
