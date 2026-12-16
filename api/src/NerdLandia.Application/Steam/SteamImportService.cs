using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Steam;

public interface ISteamImportService
{
    Task<SteamImportResult> ImportAsync(Guid userId, SteamImportRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Imports a public Steam library into the user's "Biblioteca Steam" list. Re-importing updates the same list:
/// new games are added (most played first, up to the list limit) and only <c>progress</c> (hours played) is
/// refreshed on games already there, so the user's status, rating and review survive.
/// </summary>
public sealed partial class SteamImportService(
    IAppDbContext db,
    ISteamWebApi steam,
    ISteamCatalogLookup lookup,
    ICatalogTranslator translator,
    IUserAccountService accounts,
    IOptions<SteamOptions> options,
    TimeProvider clock,
    ILogger<SteamImportService> logger) : ISteamImportService
{
    public async Task<SteamImportResult> ImportAsync(Guid userId, SteamImportRequest request, CancellationToken cancellationToken)
    {
        if (!options.Value.IsImportConfigured)
        {
            throw new ServiceUnavailableException("steam_not_configured", "A importação da Steam não está configurada neste servidor.");
        }

        if (!SteamProfileReference.TryParse(request.Profile, out var reference))
        {
            throw RequestValidationException.For(
                "profile",
                "Informe o SteamID64, a URL do perfil (steamcommunity.com/profiles/... ou /id/...) ou o nome personalizado.");
        }

        var steamId = reference!.SteamId
            ?? await steam.ResolveVanityUrlAsync(reference.VanityName!, cancellationToken)
            ?? throw ProfileNotFound();
        var profile = await steam.GetProfileAsync(steamId, cancellationToken) ?? throw ProfileNotFound();
        if (!profile.IsPublic)
        {
            throw ProfilePrivate();
        }

        var owned = await steam.GetOwnedGamesAsync(steamId, cancellationToken);
        if (owned is null || owned.Count == 0)
        {
            // Steam answers an empty "response" when the game details are private.
            throw ProfilePrivate();
        }

        var games = owned
            .Where(g => g.AppId > 0)
            .GroupBy(g => g.AppId)
            .Select(g => g.MaxBy(x => x.PlaytimeMinutes)!)
            .OrderByDescending(g => g.PlaytimeMinutes)
            .ThenBy(g => g.AppId)
            .ToList();

        IReadOnlyDictionary<long, CatalogItemDto> matches;
        try
        {
            matches = await lookup.FindBySteamAppIdsAsync([.. games.Select(g => g.AppId)], cancellationToken);
        }
        catch (CatalogProviderException ex)
        {
            throw new CatalogUnavailableException("O catálogo de jogos (IGDB) está indisponível no momento. Tente novamente em instantes.", ex);
        }

        // Most played first; two Steam apps of the same IGDB game (e.g. a re-release) keep the most played one.
        var candidates = games
            .Where(g => matches.ContainsKey(g.AppId))
            .Select(g => (Game: g, Item: matches[g.AppId]))
            .DistinctBy(c => c.Item.SourceId)
            .ToList();
        var unmatched = games.Count(g => !matches.ContainsKey(g.AppId));

        var translated = await translator.TranslateAsync([.. candidates.Select(c => c.Item)], cancellationToken);
        candidates = [.. candidates.Select((c, index) => (c.Game, translated[index]))];

        var (listId, imported, updated) = await db.ExecuteInTransactionAsync(
            ct => SaveAsync(userId, steamId, candidates, ct),
            cancellationToken);

        LogImported(userId, games.Count, imported, updated, unmatched);
        return new SteamImportResult(listId, steamId, owned.Count, imported, updated, unmatched);
    }

    /// <summary>Whole hours played (floor of <c>playtime_forever / 60</c>).</summary>
    internal static int ProgressFor(SteamOwnedGame game) => Math.Max(game.PlaytimeMinutes, 0) / 60;

    internal static string FreeListName(IReadOnlyCollection<string> normalizedNames)
    {
        var name = ListRules.SteamLibraryName;
        for (var n = 2; normalizedNames.Contains(UserList.Normalize(name)); n++)
        {
            name = $"{ListRules.SteamLibraryName} ({n})";
        }

        return name;
    }

    private async Task<(Guid ListId, int Imported, int Updated)> SaveAsync(
        Guid userId,
        string steamId,
        IReadOnlyList<(SteamOwnedGame Game, CatalogItemDto Item)> candidates,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var list = await db.Lists
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.OwnerId == userId && l.Kind == ListKind.Steam, cancellationToken);
        var isNew = list is null;
        if (list is null)
        {
            var names = await db.Lists.Where(l => l.OwnerId == userId).Select(l => l.NormalizedName).ToListAsync(cancellationToken);
            list = UserList.CreateSteamLibrary(userId, FreeListName(names), names.Count, now);
            db.Lists.Add(list);
        }

        var existing = list.Items.ToDictionary(i => i.CatalogId);
        int imported = 0, updated = 0;
        foreach (var (game, item) in candidates)
        {
            var catalogId = new CatalogId(MediaType.Game, item.SourceId);
            var progress = ProgressFor(game);
            if (existing.TryGetValue(catalogId, out var current))
            {
                if (current.Progress != progress)
                {
                    current.SetProgress(progress, now);
                    updated++;
                }

                continue;
            }

            if (list.Items.Count >= ListRules.MaxItemsPerList)
            {
                continue;
            }

            var snapshot = new CatalogSnapshot(catalogId, item.Title, item.PosterUrl, item.BackdropUrl, item.ReleaseYear, item.Genres);
            var added = list.AddItem(snapshot, game.PlaytimeMinutes > 0 ? ListItemStatus.InProgress : ListItemStatus.Planned, now);
            added.SetProgress(progress, now);
            existing[catalogId] = added;
            if (!isNew)
            {
                db.ListItems.Add(added);
            }

            imported++;
        }

        list.Touch(now);
        await db.SaveChangesAsync(cancellationToken);
        await accounts.SetSteamIdAsync(userId, steamId, cancellationToken);
        return (list.Id, imported, updated);
    }

    private static NotFoundException ProfileNotFound() => new("Perfil da Steam não encontrado.");

    private static ConflictException ProfilePrivate() => new(
        "steam_profile_private",
        "O perfil ou a lista de jogos está privado na Steam. Deixe \"Detalhes dos jogos\" como público e tente de novo.");

    [LoggerMessage(Level = LogLevel.Information, Message = "Steam import for user {UserId}: {Games} games, {Imported} imported, {Updated} updated, {Unmatched} unmatched")]
    private partial void LogImported(Guid userId, int games, int imported, int updated, int unmatched);
}
