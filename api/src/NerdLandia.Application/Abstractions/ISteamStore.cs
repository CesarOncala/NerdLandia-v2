using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;

namespace NerdLandia.Application.Abstractions;

/// <summary>
/// Port over Steam's public store endpoints (no key). Implementations throw on transport/HTTP failures and
/// return <c>null</c> only for definitive answers ("this app has no such data"), so failures are never cached.
/// </summary>
public interface ISteamStore
{
    /// <returns><c>null</c> when Steam reports the app does not exist in the store (<c>success: false</c>).</returns>
    Task<SteamAppDetails?> GetAppDetailsAsync(long appId, CancellationToken cancellationToken);

    /// <returns><c>null</c> when the app has no reviews.</returns>
    Task<SteamReviewsDto?> GetReviewsAsync(long appId, CancellationToken cancellationToken);

    /// <returns><c>null</c> when Steam does not report a player count for the app.</returns>
    Task<int?> GetCurrentPlayersAsync(long appId, CancellationToken cancellationToken);
}

/// <summary>
/// Port over the Steam Web API (needs <see cref="SteamOptions.ApiKey"/>). Implementations throw
/// <see cref="Common.ServiceUnavailableException"/> when Steam fails.
/// </summary>
public interface ISteamWebApi
{
    /// <returns>The SteamID64, or <c>null</c> when no profile uses that custom URL.</returns>
    Task<string?> ResolveVanityUrlAsync(string vanityName, CancellationToken cancellationToken);

    /// <returns><c>null</c> when the profile does not exist.</returns>
    Task<SteamProfileSummary?> GetProfileAsync(string steamId, CancellationToken cancellationToken);

    /// <returns>The games, or <c>null</c> when Steam hides them (private profile or private game details).</returns>
    Task<IReadOnlyList<SteamOwnedGame>?> GetOwnedGamesAsync(string steamId, CancellationToken cancellationToken);
}

/// <param name="IsPublic">Community visibility "public" (3).</param>
public sealed record SteamProfileSummary(string SteamId, bool IsPublic);

/// <summary>Finds catalog games (IGDB) by Steam app id, in bulk.</summary>
public interface ISteamCatalogLookup
{
    /// <returns>Steam app id mapped to the matching game (without synopsis); unknown ids are left out.</returns>
    Task<IReadOnlyDictionary<long, CatalogItemDto>> FindBySteamAppIdsAsync(IReadOnlyCollection<long> appIds, CancellationToken cancellationToken);
}
