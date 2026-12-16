using System.Text.Json.Serialization;
using NerdLandia.Application.Steam;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Application.Catalog;

/// <summary>Contract type <c>CatalogItem</c>.</summary>
public record CatalogItemDto
{
    [JsonPropertyOrder(-10)]
    public string Id => new CatalogId(Type, SourceId).ToString();

    [JsonPropertyOrder(-9)]
    public MediaSource Source => Type.SourceOf();

    [JsonPropertyOrder(-8)]
    public required long SourceId { get; init; }

    [JsonPropertyOrder(-7)]
    public required MediaType Type { get; init; }

    [JsonPropertyOrder(-6)]
    public required string Title { get; init; }

    [JsonPropertyOrder(-5)]
    public string? Overview { get; init; }

    /// <summary>ISO 639-1 language of <see cref="Overview"/> ("pt" after translation), or null when there is no overview.</summary>
    [JsonPropertyOrder(-5)]
    public string? OverviewLanguage { get; init; }

    [JsonPropertyOrder(-4)]
    public string? PosterUrl { get; init; }

    [JsonPropertyOrder(-3)]
    public string? BackdropUrl { get; init; }

    [JsonPropertyOrder(-2)]
    public int? ReleaseYear { get; init; }

    /// <summary>0 to 10, one decimal place.</summary>
    [JsonPropertyOrder(-1)]
    public double? Rating { get; init; }

    [JsonPropertyOrder(0)]
    public IReadOnlyList<string> Genres { get; init; } = [];
}

public enum CompanyRole
{
    Production,
    Developer,
    Publisher,
}

public sealed record CompanyDto(string Name, string? LogoUrl, CompanyRole Role);

public sealed record TrailerDto(string Name, string YoutubeKey, string Url, string ThumbnailUrl)
{
    public static TrailerDto FromYoutube(string name, string key) => new(
        name,
        key,
        $"https://www.youtube.com/watch?v={key}",
        $"https://i.ytimg.com/vi/{key}/hqdefault.jpg");
}

public sealed record CatalogImagesDto(
    IReadOnlyList<string> Backdrops,
    IReadOnlyList<string> Posters,
    IReadOnlyList<string> Screenshots)
{
    public const int MaxPerKind = 12;

    public static CatalogImagesDto Empty { get; } = new([], [], []);
}

public sealed record WebsiteDto(string Label, string Url);

/// <summary>Contract type <c>CatalogDetails</c>.</summary>
public sealed record CatalogDetailsDto : CatalogItemDto
{
    public const int MaxSimilar = 12;

    public string? Tagline { get; init; }

    /// <summary>yyyy-MM-dd.</summary>
    public string? ReleaseDate { get; init; }

    public int? RuntimeMinutes { get; init; }

    public int? Seasons { get; init; }

    public int? Episodes { get; init; }

    public string? Status { get; init; }

    public IReadOnlyList<CompanyDto> Companies { get; init; } = [];

    public IReadOnlyList<string> Platforms { get; init; } = [];

    public IReadOnlyList<TrailerDto> Trailers { get; init; } = [];

    public CatalogImagesDto Images { get; init; } = CatalogImagesDto.Empty;

    public IReadOnlyList<WebsiteDto> Websites { get; init; } = [];

    public IReadOnlyList<CatalogItemDto> Similar { get; init; } = [];

    /// <summary>Steam store data; only for games sold on Steam, null when Steam fails.</summary>
    public SteamInfoDto? Steam { get; init; }
}

public sealed record TrendingResponse(IReadOnlyList<CatalogItemDto> Items);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, bool HasMore);

/// <summary>One page returned by a provider.</summary>
public sealed record CatalogPage(IReadOnlyList<CatalogItemDto> Items, bool HasMore)
{
    public static CatalogPage Empty { get; } = new([], false);
}
