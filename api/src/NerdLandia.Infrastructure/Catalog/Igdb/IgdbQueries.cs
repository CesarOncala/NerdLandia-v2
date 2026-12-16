using System.Globalization;
using System.Text;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>Apicalypse queries. Kept in one place so they can be unit-tested and reviewed together.</summary>
internal static class IgdbQueries
{
    public const int PageSize = 20;

    public const string ItemFields =
        "name,summary,storyline,cover.image_id,artworks.image_id,screenshots.image_id,first_release_date,total_rating,genres.name";

    public const string DetailFields =
        ItemFields
        + ",platforms.name,platforms.abbreviation"
        + ",involved_companies.developer,involved_companies.publisher,involved_companies.company.name,involved_companies.company.logo.image_id"
        + ",videos.name,videos.video_id,websites.url,websites.type,game_status.status"
        + ",similar_games.name,similar_games.summary,similar_games.cover.image_id,similar_games.artworks.image_id"
        + ",similar_games.screenshots.image_id,similar_games.first_release_date,similar_games.total_rating,similar_games.genres.name"
        + ",external_games.uid,external_games.external_game_source";

    /// <summary>https://api-docs.igdb.com/#external-game-source (the old <c>category</c> field was replaced).</summary>
    public const int SteamExternalSource = 1;

    /// <summary>IGDB returns at most 500 rows per query.</summary>
    public const int MaxLimit = 500;

    private const string SteamLookupFields =
        "uid,game.name,game.cover.image_id,game.artworks.image_id,game.screenshots.image_id,game.first_release_date,game.total_rating,game.genres.name";

    // Main games, standalone expansions, remakes, remasters, expanded games and ports (no DLCs, bundles, mods...).
    private const string GameTypes = "(0,4,8,9,10,11)";

    public static string Popularity(int popularityType) => string.Create(
        CultureInfo.InvariantCulture,
        $"fields game_id,value; where popularity_type = {popularityType}; sort value desc; limit {PageSize};");

    public static string GamesByIds(IEnumerable<long> ids)
    {
        var list = string.Join(',', ids.Select(id => id.ToString(CultureInfo.InvariantCulture)));
        return $"fields {ItemFields}; where id = ({list}); limit {PageSize};";
    }

    /// <summary>Games for a batch of Steam app ids (the caller keeps batches well under <see cref="MaxLimit"/>).</summary>
    public static string BySteamAppIds(IEnumerable<long> appIds)
    {
        var uids = string.Join(',', appIds.Select(id => string.Create(CultureInfo.InvariantCulture, $"\"{id}\"")));
        return string.Create(
            CultureInfo.InvariantCulture,
            $"fields {SteamLookupFields}; where external_game_source = {SteamExternalSource} & uid = ({uids}); limit {MaxLimit};");
    }

    /// <summary>Asks for one extra row to know whether there is a next page.</summary>
    public static string Search(string text, int page) => string.Create(
        CultureInfo.InvariantCulture,
        $"search \"{Escape(text)}\"; fields {ItemFields}; where game_type = {GameTypes}; limit {PageSize + 1}; offset {(page - 1) * PageSize};");

    public static string Details(long id) => string.Create(
        CultureInfo.InvariantCulture,
        $"fields {DetailFields}; where id = {id}; limit 1;");

    /// <summary>Removes characters that could break out of the quoted search string.</summary>
    internal static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is not ('"' or '\\' or ';') && !char.IsControl(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim();
    }
}
