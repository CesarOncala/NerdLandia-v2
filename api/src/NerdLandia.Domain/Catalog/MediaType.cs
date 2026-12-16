namespace NerdLandia.Domain.Catalog;

public enum MediaType
{
    Movie,
    Tv,
    Game,
}

public enum MediaSource
{
    Tmdb,
    Igdb,
}

public static class MediaTypes
{
    public static IReadOnlyList<MediaType> All { get; } = [MediaType.Movie, MediaType.Tv, MediaType.Game];

    /// <summary>Contract value: "movie", "tv" or "game".</summary>
    public static string ToContractValue(this MediaType type) => type switch
    {
        MediaType.Movie => "movie",
        MediaType.Tv => "tv",
        MediaType.Game => "game",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static bool TryParse(string? value, out MediaType type)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "movie":
                type = MediaType.Movie;
                return true;
            case "tv":
                type = MediaType.Tv;
                return true;
            case "game":
                type = MediaType.Game;
                return true;
            default:
                type = default;
                return false;
        }
    }

    public static MediaSource SourceOf(this MediaType type) =>
        type == MediaType.Game ? MediaSource.Igdb : MediaSource.Tmdb;
}
