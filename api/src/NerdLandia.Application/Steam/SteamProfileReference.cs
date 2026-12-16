using System.Text.RegularExpressions;

namespace NerdLandia.Application.Steam;

/// <summary>
/// What the user typed to identify a Steam profile: a SteamID64, a <c>/profiles/&lt;id&gt;</c> URL,
/// an <c>/id/&lt;name&gt;</c> URL or just the custom (vanity) name.
/// </summary>
public sealed partial record SteamProfileReference
{
    private SteamProfileReference(string? steamId, string? vanityName)
    {
        SteamId = steamId;
        VanityName = vanityName;
    }

    /// <summary>Set when the input already carries the SteamID64.</summary>
    public string? SteamId { get; }

    /// <summary>Set when the id must be resolved with ResolveVanityURL.</summary>
    public string? VanityName { get; }

    public static bool TryParse(string? input, out SteamProfileReference? reference)
    {
        reference = null;
        var text = input?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 200)
        {
            return false;
        }

        if (SteamId64().IsMatch(text))
        {
            reference = new SteamProfileReference(text, null);
            return true;
        }

        if (ProfileUrl().Match(text) is { Success: true } url)
        {
            var kind = url.Groups["kind"].Value;
            var value = url.Groups["value"].Value;
            if (kind.Equals("profiles", StringComparison.OrdinalIgnoreCase))
            {
                if (!SteamId64().IsMatch(value))
                {
                    return false;
                }

                reference = new SteamProfileReference(value, null);
                return true;
            }

            text = value;
        }

        if (VanityPattern().IsMatch(text))
        {
            reference = new SteamProfileReference(null, text);
            return true;
        }

        return false;
    }

    // Individual accounts: 7656119xxxxxxxxxx (17 digits).
    [GeneratedRegex("^7656119[0-9]{10}$")]
    private static partial Regex SteamId64();

    [GeneratedRegex(@"^(?:https?://)?(?:www\.)?steamcommunity\.com/(?<kind>profiles|id)/(?<value>[^/?#\s]+)/?(?:[?#].*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ProfileUrl();

    [GeneratedRegex("^[A-Za-z0-9_-]{2,32}$")]
    private static partial Regex VanityPattern();
}
