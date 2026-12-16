namespace NerdLandia.Application.Steam;

/// <summary>Contract type <c>SteamInfo</c>: Steam store data (Brazil) for a game. Each part may be missing.</summary>
public sealed record SteamInfoDto(
    long AppId,
    string StoreUrl,
    bool IsFree,
    SteamPriceDto? Price,
    SteamReviewsDto? Reviews,
    int? CurrentPlayers);

/// <param name="Initial">Price in currency units (reais), e.g. 199.9.</param>
/// <param name="Final">Current price, discount applied.</param>
public sealed record SteamPriceDto(string Currency, decimal Initial, decimal Final, int DiscountPercent);

/// <param name="Summary">Steam's own pt-BR label, e.g. "Muito positivas".</param>
public sealed record SteamReviewsDto(string Summary, int PositivePercent, int Total);

/// <summary>Store page data (appdetails) the API uses.</summary>
/// <param name="Description">Short description with HTML removed, in the store language when Steam has it.</param>
public sealed record SteamAppDetails(bool IsFree, SteamPriceDto? Price, string? Description);

/// <param name="PlaytimeMinutes">Total playtime ("playtime_forever").</param>
public sealed record SteamOwnedGame(long AppId, string? Name, int PlaytimeMinutes);

public sealed record SteamImportRequest(string? Profile);

/// <summary>Contract type <c>SteamImportResult</c>.</summary>
public sealed record SteamImportResult(
    Guid ListId,
    string SteamId,
    int TotalGames,
    int Imported,
    int Updated,
    int Unmatched);
