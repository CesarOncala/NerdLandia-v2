using System.Text.Json.Serialization;

namespace NerdLandia.Infrastructure.Catalog.Tmdb;

// Shapes of the TMDb v3 responses we use (snake_case on the wire).

internal sealed record TmdbPage<T>(int Page, IReadOnlyList<T>? Results, int TotalPages, int TotalResults);

internal sealed record TmdbListResult(
    long Id,
    string? MediaType,
    string? Title,
    string? Name,
    string? Overview,
    string? PosterPath,
    string? BackdropPath,
    string? ReleaseDate,
    string? FirstAirDate,
    double? VoteAverage,
    int? VoteCount,
    IReadOnlyList<int>? GenreIds);

internal sealed record TmdbGenre(int Id, string Name);

internal sealed record TmdbGenreList(IReadOnlyList<TmdbGenre>? Genres);

internal sealed record TmdbCompany(long Id, string? Name, string? LogoPath);

internal sealed record TmdbVideo(
    [property: JsonPropertyName("iso_639_1")] string? Language,
    string? Name,
    string? Key,
    string? Site,
    string? Type,
    bool Official,
    DateTimeOffset? PublishedAt);

internal sealed record TmdbVideos(IReadOnlyList<TmdbVideo>? Results);

internal sealed record TmdbImage(
    string? FilePath,
    [property: JsonPropertyName("iso_639_1")] string? Language,
    double? VoteAverage);

internal sealed record TmdbImages(IReadOnlyList<TmdbImage>? Backdrops, IReadOnlyList<TmdbImage>? Posters);

internal sealed record TmdbEpisode(int? Runtime);

internal sealed record TmdbExternalIds(string? ImdbId);

/// <summary>Movie or TV details (fields that only exist for one of them are simply null for the other).</summary>
internal sealed record TmdbDetails
{
    public long Id { get; init; }

    public string? Title { get; init; }

    public string? Name { get; init; }

    public string? Overview { get; init; }

    public string? Tagline { get; init; }

    public string? PosterPath { get; init; }

    public string? BackdropPath { get; init; }

    public string? ReleaseDate { get; init; }

    public string? FirstAirDate { get; init; }

    public int? Runtime { get; init; }

    public IReadOnlyList<int>? EpisodeRunTime { get; init; }

    public TmdbEpisode? LastEpisodeToAir { get; init; }

    public int? NumberOfSeasons { get; init; }

    public int? NumberOfEpisodes { get; init; }

    public string? Status { get; init; }

    public double? VoteAverage { get; init; }

    public int? VoteCount { get; init; }

    public string? Homepage { get; init; }

    public string? ImdbId { get; init; }

    public TmdbExternalIds? ExternalIds { get; init; }

    public IReadOnlyList<TmdbGenre>? Genres { get; init; }

    public IReadOnlyList<TmdbCompany>? ProductionCompanies { get; init; }

    public IReadOnlyList<TmdbCompany>? Networks { get; init; }

    public TmdbVideos? Videos { get; init; }

    public TmdbImages? Images { get; init; }

    public TmdbPage<TmdbListResult>? Similar { get; init; }

    public TmdbPage<TmdbListResult>? Recommendations { get; init; }
}
