using System.Globalization;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Steam;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>Maps IGDB payloads to contract DTOs. Pure; covered by fixture-based unit tests.</summary>
internal sealed class IgdbMapper(string imageBaseUrl, TimeProvider clock)
{
    public const string CoverSize = "t_cover_big";
    public const string BannerSize = "t_1080p";
    public const string ScreenshotSize = "t_screenshot_big";
    public const string LogoSize = "t_logo_med";
    private const int MaxTrailers = 10;

    // https://api-docs.igdb.com/#website-type
    private static readonly Dictionary<int, string> WebsiteLabels = new()
    {
        [1] = "Site oficial",
        [2] = "Wiki da comunidade",
        [3] = "Wikipedia",
        [4] = "Facebook",
        [5] = "X (Twitter)",
        [6] = "Twitch",
        [8] = "Instagram",
        [9] = "YouTube",
        [10] = "App Store (iPhone)",
        [11] = "App Store (iPad)",
        [12] = "Google Play",
        [13] = "Steam",
        [14] = "Reddit",
        [15] = "itch.io",
        [16] = "Epic Games Store",
        [17] = "GOG",
        [18] = "Discord",
        [19] = "Bluesky",
        [22] = "Xbox",
        [23] = "PlayStation",
        [24] = "Nintendo",
        [25] = "Meta",
        [26] = "Game Jolt",
    };

    private readonly string _imageBaseUrl = imageBaseUrl.EndsWith('/') ? imageBaseUrl : imageBaseUrl + "/";

    public string? Image(string? imageId, string size) =>
        string.IsNullOrWhiteSpace(imageId) ? null : $"{_imageBaseUrl}{size}/{imageId}.jpg";

    public CatalogItemDto? ToItem(IgdbGame game)
    {
        if (game.Id <= 0 || string.IsNullOrWhiteSpace(game.Name))
        {
            return null;
        }

        return new CatalogItemDto
        {
            SourceId = game.Id,
            Type = MediaType.Game,
            Title = game.Name.Trim(),
            Overview = Blank(game.Summary) ?? Blank(game.Storyline),
            OverviewLanguage = (Blank(game.Summary) ?? Blank(game.Storyline)) is null ? null : "en",
            PosterUrl = Image(game.Cover?.ImageId, CoverSize),
            BackdropUrl = Banner(game),
            ReleaseYear = ReleaseDate(game.FirstReleaseDate)?.Year,
            Rating = Rating(game.TotalRating),
            Genres = [.. (game.Genres ?? []).Select(g => Blank(g.Name)).OfType<string>().Select(GameGenres.Localize).Distinct(StringComparer.OrdinalIgnoreCase)],
        };
    }

    public IReadOnlyList<CatalogItemDto> ToItems(IEnumerable<IgdbGame>? games) =>
        [.. (games ?? []).Select(ToItem).OfType<CatalogItemDto>()];

    public CatalogDetailsDto? ToDetails(IgdbGame game)
    {
        if (ToItem(game) is not { } item)
        {
            return null;
        }

        var releaseDate = ReleaseDate(game.FirstReleaseDate);
        return new CatalogDetailsDto
        {
            SourceId = item.SourceId,
            Type = item.Type,
            Title = item.Title,
            Overview = item.Overview,
            OverviewLanguage = item.OverviewLanguage,
            PosterUrl = item.PosterUrl,
            BackdropUrl = item.BackdropUrl,
            ReleaseYear = item.ReleaseYear,
            Rating = item.Rating,
            Genres = item.Genres,
            Tagline = null,
            ReleaseDate = releaseDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Status = Blank(game.GameStatus?.Status) ?? (releaseDate is { } date && date <= clock.GetUtcNow().UtcDateTime ? "Released" : null),
            Companies = Companies(game.InvolvedCompanies),
            Platforms = [.. (game.Platforms ?? []).Select(p => Blank(p.Name)).OfType<string>().Distinct()],
            Trailers = Trailers(game.Videos),
            Images = new CatalogImagesDto(
                Backdrops: Images(game.Artworks, BannerSize),
                Posters: item.PosterUrl is null ? [] : [item.PosterUrl],
                Screenshots: Images(game.Screenshots, ScreenshotSize)),
            Websites = WithSteamStore(Websites(game.Websites), SteamAppId(game)),
            Similar = [.. ToItems(game.SimilarGames).Take(CatalogDetailsDto.MaxSimilar)],
        };
    }

    /// <summary>Developers first, then publishers. A company with both roles appears once per role.</summary>
    private IReadOnlyList<CompanyDto> Companies(IEnumerable<IgdbInvolvedCompany>? involved)
    {
        var list = (involved ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Company?.Name)).ToList();
        var developers = list.Where(c => c.Developer).Select(c => ToCompany(c.Company!, CompanyRole.Developer));
        var publishers = list.Where(c => c.Publisher).Select(c => ToCompany(c.Company!, CompanyRole.Publisher));
        return [.. developers.Concat(publishers).DistinctBy(c => (c.Name, c.Role))];
    }

    private CompanyDto ToCompany(IgdbCompany company, CompanyRole role) =>
        new(company.Name!.Trim(), Image(company.Logo?.ImageId, LogoSize), role);

    /// <summary>IGDB videos are YouTube ids; names containing "trailer" come first.</summary>
    private static IReadOnlyList<TrailerDto> Trailers(IEnumerable<IgdbVideo>? videos) =>
        [.. (videos ?? [])
            .Where(v => !string.IsNullOrWhiteSpace(v.VideoId))
            .Select((v, index) => (Video: v, Index: index))
            .OrderBy(x => x.Video.Name?.Contains("trailer", StringComparison.OrdinalIgnoreCase) == true ? 0 : 1)
            .ThenBy(x => x.Index)
            .Select(x => x.Video)
            .DistinctBy(v => v.VideoId)
            .Take(MaxTrailers)
            .Select(v => TrailerDto.FromYoutube(Blank(v.Name) ?? "Trailer", v.VideoId!.Trim()))];

    internal static IReadOnlyList<WebsiteDto> Websites(IEnumerable<IgdbWebsite>? websites) =>
        [.. (websites ?? [])
            .Where(w => Uri.TryCreate(w.Url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            .OrderBy(w => w.Type == 1 ? 0 : 1)
            .ThenBy(w => w.Type ?? int.MaxValue)
            .DistinctBy(w => w.Url)
            .Select(w => new WebsiteDto(Label(w), w.Url!))];

    /// <summary>The Steam app id from <c>external_games</c> (source Steam), or from a Steam store website link.</summary>
    internal static long? SteamAppId(IgdbGame game)
    {
        var fromExternal = (game.ExternalGames ?? [])
            .Where(e => e.ExternalGameSource == IgdbQueries.SteamExternalSource)
            .Select(e => long.TryParse(e.Uid, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : (long?)null)
            .FirstOrDefault(id => id is not null);
        return fromExternal ?? (game.Websites ?? []).Select(w => SteamText.AppIdFromStoreUrl(w.Url)).FirstOrDefault(id => id is not null);
    }

    /// <summary>
    /// Guarantees the Steam store link for the app id IGDB knows (the details carry the app id this way, see ADR 0006).
    /// Steam links pointing to other apps (DLCs, soundtracks) are dropped so every Steam link is the game itself.
    /// </summary>
    internal static IReadOnlyList<WebsiteDto> WithSteamStore(IReadOnlyList<WebsiteDto> websites, long? appId)
    {
        if (appId is not { } id)
        {
            return websites;
        }

        var kept = websites.Where(w => SteamText.AppIdFromStoreUrl(w.Url) is not { } other || other == id).ToList();
        if (!kept.Exists(w => SteamText.AppIdFromStoreUrl(w.Url) == id))
        {
            kept.Add(new WebsiteDto("Steam", SteamText.StoreUrl(id)));
        }

        return kept;
    }

    private static string Label(IgdbWebsite website) =>
        website.Type is { } type && WebsiteLabels.TryGetValue(type, out var label)
            ? label
            : new Uri(website.Url!).Host.Replace("www.", string.Empty, StringComparison.OrdinalIgnoreCase);

    private string? Banner(IgdbGame game) =>
        Image(FirstImageId(game.Artworks) ?? FirstImageId(game.Screenshots), BannerSize);

    private List<string> Images(IEnumerable<IgdbImage>? images, string size) =>
        [.. (images ?? [])
            .Select(i => Image(i.ImageId, size))
            .OfType<string>()
            .Distinct()
            .Take(CatalogImagesDto.MaxPerKind)];

    private static string? FirstImageId(IEnumerable<IgdbImage>? images) =>
        images?.Select(i => i.ImageId).FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));

    internal static DateTime? ReleaseDate(long? unixSeconds) =>
        unixSeconds is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime : null;

    internal static double? Rating(double? totalRating) =>
        totalRating is > 0 ? Math.Round(Math.Clamp(totalRating.Value, 0, 100) / 10, 1, MidpointRounding.AwayFromZero) : null;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
