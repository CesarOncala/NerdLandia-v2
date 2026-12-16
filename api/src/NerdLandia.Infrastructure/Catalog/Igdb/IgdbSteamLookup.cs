using System.Globalization;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>
/// Maps Steam app ids to IGDB games through <c>external_games</c>, in batches (one query per
/// <see cref="SteamOptions.ImportBatchSize"/> ids, paced by <see cref="SteamOptions.ImportBatchDelay"/> to respect
/// IGDB's 4 requests/s). Titles, images and genres come straight from that query: no per-game details call.
/// </summary>
internal sealed class IgdbSteamLookup(
    IgdbClient client,
    IOptions<IgdbOptions> igdbOptions,
    IOptions<SteamOptions> steamOptions,
    TimeProvider clock) : ISteamCatalogLookup
{
    private readonly IgdbMapper _mapper = new(igdbOptions.Value.ImageBaseUrl, clock);

    public async Task<IReadOnlyDictionary<long, CatalogItemDto>> FindBySteamAppIdsAsync(
        IReadOnlyCollection<long> appIds,
        CancellationToken cancellationToken)
    {
        var options = steamOptions.Value;
        var batchSize = Math.Clamp(options.ImportBatchSize, 1, IgdbQueries.MaxLimit);
        var result = new Dictionary<long, CatalogItemDto>();
        var first = true;
        foreach (var batch in appIds.Where(id => id > 0).Distinct().Chunk(batchSize))
        {
            if (!first && options.ImportBatchDelay > TimeSpan.Zero)
            {
                await Task.Delay(options.ImportBatchDelay, clock, cancellationToken);
            }

            first = false;
            var rows = await client.QueryAsync<IgdbExternalGameRow>("external_games", IgdbQueries.BySteamAppIds(batch), cancellationToken);
            foreach (var row in rows)
            {
                if (long.TryParse(row.Uid, NumberStyles.None, CultureInfo.InvariantCulture, out var appId) && row.Game is { } game && _mapper.ToItem(game) is { } item)
                {
                    // Synopses are not needed in a list (and would only cost translations).
                    result.TryAdd(appId, item with { Overview = null, OverviewLanguage = null });
                }
            }
        }

        return result;
    }
}
