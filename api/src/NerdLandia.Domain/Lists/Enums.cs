namespace NerdLandia.Domain.Lists;

public enum ListKind
{
    Favorites,
    Custom,

    /// <summary>"Biblioteca Steam": filled by the Steam import, at most one per user.</summary>
    Steam,
}

public enum ListItemStatus
{
    Planned,
    InProgress,
    Completed,
    OnHold,
    Dropped,
}
