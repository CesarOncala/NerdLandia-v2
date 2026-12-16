using System.Globalization;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Infrastructure.Catalog.Tmdb;

/// <summary>Maps TMDb payloads to contract DTOs. Pure; covered by fixture-based unit tests.</summary>
internal sealed class TmdbMapper(string imageBaseUrl)
{
    public const string PosterSize = "w500";
    public const string BackdropSize = "w1280";
    public const string LogoSize = "w185";
    public const string PrimaryLanguage = "pt";
    public const string FallbackLanguage = "en";
    private const int MaxTrailers = 10;

    private readonly string _imageBaseUrl = imageBaseUrl.EndsWith('/') ? imageBaseUrl : imageBaseUrl + "/";

    public string? Image(string? path, string size) =>
        string.IsNullOrWhiteSpace(path) ? null : $"{_imageBaseUrl}{size}{(path.StartsWith('/') ? path : "/" + path)}";

    /// <summary>Converts a search/trending row. Returns null for rows that are not movies/series (e.g. people).</summary>
    public CatalogItemDto? ToItem(TmdbListResult row, MediaType? requestedType, IReadOnlyDictionary<int, string> genres)
    {
        var type = ResolveType(row.MediaType, requestedType);
        if (type is null)
        {
            return null;
        }

        var title = FirstNonBlank(row.Title, row.Name);
        if (title is null || row.Id <= 0)
        {
            return null;
        }

        return new CatalogItemDto
        {
            SourceId = row.Id,
            Type = type.Value,
            Title = title,
            Overview = Blank(row.Overview),
            OverviewLanguage = Blank(row.Overview) is null ? null : PrimaryLanguage,
            PosterUrl = Image(row.PosterPath, PosterSize),
            BackdropUrl = Image(row.BackdropPath, BackdropSize),
            ReleaseYear = Year(row.ReleaseDate ?? row.FirstAirDate),
            Rating = Rating(row.VoteAverage, row.VoteCount),
            Genres = [.. (row.GenreIds ?? []).Select(id => genres.GetValueOrDefault(id)).OfType<string>()],
        };
    }

    public IReadOnlyList<CatalogItemDto> ToItems(IEnumerable<TmdbListResult>? rows, MediaType? requestedType, IReadOnlyDictionary<int, string> genres) =>
        [.. (rows ?? []).Select(r => ToItem(r, requestedType, genres)).OfType<CatalogItemDto>()];

    /// <param name="fallback">Same entry in the fallback language, used when the pt-BR overview/tagline is empty.</param>
    public CatalogDetailsDto ToDetails(TmdbDetails details, MediaType type, IReadOnlyDictionary<int, string> genres, TmdbDetails? fallback = null)
    {
        var releaseDate = Blank(type == MediaType.Movie ? details.ReleaseDate : details.FirstAirDate);
        var similarSource = details.Recommendations?.Results is { Count: > 0 } recommendations
            ? recommendations
            : details.Similar?.Results;
        var imdbId = details.ImdbId ?? details.ExternalIds?.ImdbId;

        return new CatalogDetailsDto
        {
            SourceId = details.Id,
            Type = type,
            Title = FirstNonBlank(details.Title, details.Name, fallback?.Title, fallback?.Name) ?? $"#{details.Id}",
            Overview = Blank(details.Overview) ?? Blank(fallback?.Overview),
            OverviewLanguage = Blank(details.Overview) is not null ? PrimaryLanguage : Blank(fallback?.Overview) is null ? null : FallbackLanguage,
            PosterUrl = Image(details.PosterPath, PosterSize),
            BackdropUrl = Image(details.BackdropPath, BackdropSize),
            ReleaseYear = Year(releaseDate),
            Rating = Rating(details.VoteAverage, details.VoteCount),
            Genres = [.. (details.Genres ?? []).Select(g => g.Name).Where(n => !string.IsNullOrWhiteSpace(n))],
            Tagline = Blank(details.Tagline) ?? Blank(fallback?.Tagline),
            ReleaseDate = releaseDate,
            RuntimeMinutes = type == MediaType.Movie ? Positive(details.Runtime) : EpisodeRuntime(details),
            Seasons = type == MediaType.Tv ? details.NumberOfSeasons : null,
            Episodes = type == MediaType.Tv ? details.NumberOfEpisodes : null,
            Status = Blank(details.Status),
            Companies = Companies(details),
            Platforms = [],
            Trailers = Trailers(details.Videos?.Results),
            Images = new CatalogImagesDto(
                Backdrops: ImageList(details.Images?.Backdrops, BackdropSize, textlessFirst: true),
                Posters: ImageList(details.Images?.Posters, PosterSize, textlessFirst: false),
                Screenshots: []),
            Websites = Websites(type, details.Id, details.Homepage, imdbId),
            Similar = [.. ToItems(similarSource, type, genres).Where(i => i.SourceId != details.Id).Take(CatalogDetailsDto.MaxSimilar)],
        };
    }

    /// <summary>YouTube trailers/teasers: Portuguese first, then English, then others; trailers before teasers; official first; newest first.</summary>
    public static IReadOnlyList<TrailerDto> Trailers(IEnumerable<TmdbVideo>? videos) =>
        [.. (videos ?? [])
            .Where(v => string.Equals(v.Site, "YouTube", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(v.Key)
                        && v.Type is "Trailer" or "Teaser")
            .OrderBy(v => LanguageRank(v.Language))
            .ThenBy(v => v.Type == "Trailer" ? 0 : 1)
            .ThenBy(v => v.Official ? 0 : 1)
            .ThenByDescending(v => v.PublishedAt)
            .DistinctBy(v => v.Key)
            .Take(MaxTrailers)
            .Select(v => TrailerDto.FromYoutube(v.Name ?? "Trailer", v.Key!))];

    private static int LanguageRank(string? language) => language switch
    {
        "pt" => 0,
        "en" => 1,
        null => 2,
        _ => 3,
    };

    private IReadOnlyList<CompanyDto> Companies(TmdbDetails details)
    {
        var companies = details.ProductionCompanies is { Count: > 0 } production ? production : details.Networks ?? [];
        return [.. companies
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .DistinctBy(c => c.Id)
            .Select(c => new CompanyDto(c.Name!, Image(c.LogoPath, LogoSize), CompanyRole.Production))];
    }

    private List<string> ImageList(IEnumerable<TmdbImage>? images, string size, bool textlessFirst) =>
        [.. (images ?? [])
            .Where(i => !string.IsNullOrWhiteSpace(i.FilePath))
            .OrderBy(i => textlessFirst ? (i.Language is null ? 0 : LanguageRank(i.Language) + 1) : LanguageRank(i.Language))
            .ThenByDescending(i => i.VoteAverage ?? 0)
            .Select(i => Image(i.FilePath, size)!)
            .Distinct()
            .Take(CatalogImagesDto.MaxPerKind)];

    private static List<WebsiteDto> Websites(MediaType type, long id, string? homepage, string? imdbId)
    {
        var sites = new List<WebsiteDto>();
        if (Uri.TryCreate(homepage, UriKind.Absolute, out var home) && home.Scheme is "http" or "https")
        {
            sites.Add(new WebsiteDto("Site oficial", homepage!));
        }

        if (!string.IsNullOrWhiteSpace(imdbId))
        {
            sites.Add(new WebsiteDto("IMDb", $"https://www.imdb.com/title/{imdbId}/"));
        }

        sites.Add(new WebsiteDto("TMDb", string.Create(CultureInfo.InvariantCulture, $"https://www.themoviedb.org/{type.ToContractValue()}/{id}")));
        return sites;
    }

    private static int? EpisodeRuntime(TmdbDetails details)
    {
        var runtimes = (details.EpisodeRunTime ?? []).Where(r => r > 0).ToList();
        return runtimes.Count > 0
            ? (int)Math.Round(runtimes.Average(), MidpointRounding.AwayFromZero)
            : Positive(details.LastEpisodeToAir?.Runtime);
    }

    private static MediaType? ResolveType(string? mediaType, MediaType? requestedType) => mediaType switch
    {
        "movie" => MediaType.Movie,
        "tv" => MediaType.Tv,
        null or "" => requestedType is MediaType.Movie or MediaType.Tv ? requestedType : null,
        _ => null,
    };

    internal static int? Year(string? date) =>
        date is { Length: >= 4 } && int.TryParse(date.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year > 0
            ? year
            : null;

    internal static double? Rating(double? voteAverage, int? voteCount) =>
        voteAverage is > 0 && voteCount is not 0
            ? Math.Round(Math.Clamp(voteAverage.Value, 0, 10), 1, MidpointRounding.AwayFromZero)
            : null;

    private static int? Positive(int? value) => value is > 0 ? value : null;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? FirstNonBlank(params string?[] values) => values.Select(Blank).FirstOrDefault(v => v is not null);
}
