using System.Globalization;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Application.Steam;

public interface ISteamInfoService
{
    /// <summary>
    /// Adds <see cref="CatalogDetailsDto.Steam"/> to a game that has a Steam store link and, when Steam has a pt-BR
    /// description, uses it as the synopsis. Never throws because of Steam: failed parts become <c>null</c>.
    /// </summary>
    Task<CatalogDetailsDto> EnrichAsync(CatalogDetailsDto details, CancellationToken cancellationToken);
}

/// <summary>
/// Store page, reviews and current players are fetched in parallel and cached separately
/// (store and reviews <see cref="SteamOptions.StoreCacheDuration"/>, players <see cref="SteamOptions.PlayersCacheDuration"/>).
/// Failures are not cached, so a Steam hiccup only costs the parts it affected.
/// </summary>
public sealed partial class SteamInfoService(
    ISteamStore store,
    HybridCache cache,
    IOptions<SteamOptions> options,
    ILogger<SteamInfoService> logger) : ISteamInfoService
{
    private const string PortugueseLanguage = "pt";
    private readonly SteamOptions _options = options.Value;

    public async Task<CatalogDetailsDto> EnrichAsync(CatalogDetailsDto details, CancellationToken cancellationToken)
    {
        if (details.Type != MediaType.Game || AppIdOf(details) is not { } appId)
        {
            return details;
        }

        var storeKey = string.Create(CultureInfo.InvariantCulture, $"steam:store:{appId}:{_options.CountryCode}:{_options.Language}");
        var reviewsKey = string.Create(CultureInfo.InvariantCulture, $"steam:reviews:{appId}:{_options.Language}");
        var playersKey = string.Create(CultureInfo.InvariantCulture, $"steam:players:{appId}");

        var appTask = PartAsync(storeKey, _options.StoreCacheDuration, appId, static (s, id, ct) => s.GetAppDetailsAsync(id, ct), "appdetails", cancellationToken);
        var reviewsTask = PartAsync(reviewsKey, _options.StoreCacheDuration, appId, static (s, id, ct) => s.GetReviewsAsync(id, ct), "reviews", cancellationToken);
        var playersTask = PartAsync(playersKey, _options.PlayersCacheDuration, appId, static (s, id, ct) => s.GetCurrentPlayersAsync(id, ct), "players", cancellationToken);
        await Task.WhenAll(appTask, reviewsTask, playersTask);

        var (appOk, app) = await appTask;
        var (reviewsOk, reviews) = await reviewsTask;
        var (playersOk, players) = await playersTask;

        if ((appOk && app is null) || (!appOk && !reviewsOk && !playersOk))
        {
            // Not sold on Steam (any more), or Steam is down altogether.
            return details;
        }

        var steam = new SteamInfoDto(
            appId,
            SteamText.StoreUrl(appId),
            app?.IsFree ?? false,
            app?.Price,
            reviews,
            players);

        return app?.Description is { } description && SteamText.LooksPortuguese(description)
            ? details with { Steam = steam, Overview = description, OverviewLanguage = PortugueseLanguage }
            : details with { Steam = steam };
    }

    /// <summary>The first Steam store link (the IGDB mapper guarantees one when IGDB knows the Steam app id).</summary>
    internal static long? AppIdOf(CatalogDetailsDto details) =>
        details.Websites.Select(w => SteamText.AppIdFromStoreUrl(w.Url)).FirstOrDefault(id => id is not null);

    private async Task<(bool Ok, T? Value)> PartAsync<T>(
        string key,
        TimeSpan duration,
        long appId,
        Func<ISteamStore, long, CancellationToken, Task<T?>> fetch,
        string part,
        CancellationToken cancellationToken)
    {
        try
        {
            var value = await cache.GetOrCreateAsync(
                key,
                (store, appId, fetch),
                static async (state, ct) => await state.fetch(state.store, state.appId, ct),
                new HybridCacheEntryOptions { Expiration = duration, LocalCacheExpiration = duration },
                cancellationToken: cancellationToken);
            return (true, value);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogPartFailed(part, appId, ex.GetType().Name, ex.Message);
            return (false, default);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Steam {Part} failed for app {AppId} ({Error}: {Reason}); returning it as null")]
    private partial void LogPartFailed(string part, long appId, string error, string reason);
}
