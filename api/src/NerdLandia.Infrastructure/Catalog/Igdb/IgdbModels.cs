namespace NerdLandia.Infrastructure.Catalog.Igdb;

// Shapes of the IGDB v4 responses we use (snake_case on the wire).

internal sealed record IgdbImage(string? ImageId);

internal sealed record IgdbNamed(long Id, string? Name);

internal sealed record IgdbPlatform(long Id, string? Name, string? Abbreviation);

internal sealed record IgdbCompany(long Id, string? Name, IgdbImage? Logo);

internal sealed record IgdbInvolvedCompany(IgdbCompany? Company, bool Developer, bool Publisher);

internal sealed record IgdbVideo(string? Name, string? VideoId);

internal sealed record IgdbWebsite(string? Url, int? Type);

internal sealed record IgdbGameStatus(string? Status);

/// <summary>An id of the game in another service; <see cref="ExternalGameSource"/> 1 = Steam (uid = app id).</summary>
internal sealed record IgdbExternalGame(string? Uid, int? ExternalGameSource);

/// <summary>Row of the <c>external_games</c> endpoint with the game expanded.</summary>
internal sealed record IgdbExternalGameRow(string? Uid, IgdbGame? Game);

internal sealed record IgdbPopularity(long GameId, double Value);

internal sealed record IgdbGame
{
    public long Id { get; init; }

    public string? Name { get; init; }

    public string? Summary { get; init; }

    public string? Storyline { get; init; }

    public IgdbImage? Cover { get; init; }

    public IReadOnlyList<IgdbImage>? Artworks { get; init; }

    public IReadOnlyList<IgdbImage>? Screenshots { get; init; }

    /// <summary>Unix time in seconds (UTC).</summary>
    public long? FirstReleaseDate { get; init; }

    /// <summary>0-100 (critics and users).</summary>
    public double? TotalRating { get; init; }

    public IReadOnlyList<IgdbNamed>? Genres { get; init; }

    public IReadOnlyList<IgdbPlatform>? Platforms { get; init; }

    public IReadOnlyList<IgdbInvolvedCompany>? InvolvedCompanies { get; init; }

    public IReadOnlyList<IgdbVideo>? Videos { get; init; }

    public IReadOnlyList<IgdbWebsite>? Websites { get; init; }

    public IgdbGameStatus? GameStatus { get; init; }

    public IReadOnlyList<IgdbGame>? SimilarGames { get; init; }

    public IReadOnlyList<IgdbExternalGame>? ExternalGames { get; init; }
}

internal sealed record TwitchTokenResponse(string? AccessToken, int ExpiresIn, string? TokenType);
