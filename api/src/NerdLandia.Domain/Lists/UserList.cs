using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Common;

namespace NerdLandia.Domain.Lists;

/// <summary>Aggregate root: a user's list of movies, series and games.</summary>
public sealed class UserList
{
    private readonly List<ListItem> _items = [];

    private UserList()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    private UserList(Guid ownerId, string name, string? description, ListKind kind, DateTime now)
    {
        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("Owner is required.", nameof(ownerId));
        }

        Id = Guid.CreateVersion7(now);
        OwnerId = ownerId;
        Kind = kind;
        CreatedAt = now;
        Name = string.Empty;
        NormalizedName = string.Empty;
        ApplyDetails(name, description, now);
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; }

    /// <summary>Upper-cased, trimmed name used to keep names unique per user (case-insensitive).</summary>
    public string NormalizedName { get; private set; }

    public string? Description { get; private set; }

    public ListKind Kind { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<ListItem> Items => _items;

    public static UserList CreateFavorites(Guid ownerId, DateTime now) =>
        new(ownerId, ListRules.FavoritesName, null, ListKind.Favorites, now);

    /// <param name="existingListCount">How many lists the owner already has (enforces the per-user limit).</param>
    public static UserList CreateCustom(Guid ownerId, string name, string? description, int existingListCount, DateTime now)
    {
        if (existingListCount >= ListRules.MaxListsPerUser)
        {
            throw new DomainConflictException("list_limit_reached", $"Você atingiu o limite de {ListRules.MaxListsPerUser} listas.");
        }

        return new UserList(ownerId, name, description, ListKind.Custom, now);
    }

    /// <summary>Creates the "Biblioteca Steam" list (<paramref name="name"/> may carry a suffix when the user already has a list with that name).</summary>
    public static UserList CreateSteamLibrary(Guid ownerId, string name, int existingListCount, DateTime now)
    {
        if (existingListCount >= ListRules.MaxListsPerUser)
        {
            throw new DomainConflictException("list_limit_reached", $"Você atingiu o limite de {ListRules.MaxListsPerUser} listas.");
        }

        return new UserList(ownerId, name, null, ListKind.Steam, now);
    }

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    public void UpdateDetails(string name, string? description, DateTime now) => ApplyDetails(name, description, now);

    public void EnsureCanBeDeleted()
    {
        if (Kind == ListKind.Favorites)
        {
            throw new DomainConflictException("favorites_cannot_be_deleted", "A lista Favoritos não pode ser apagada.");
        }
    }

    public bool Contains(CatalogId catalogId) => _items.Exists(i => i.CatalogId == catalogId);

    public ListItem AddItem(CatalogSnapshot snapshot, ListItemStatus status, DateTime now)
    {
        if (Contains(snapshot.CatalogId))
        {
            throw new DomainConflictException("item_already_in_list", "Este item já está na lista.");
        }

        if (_items.Count >= ListRules.MaxItemsPerList)
        {
            throw new DomainConflictException("item_limit_reached", $"Uma lista pode ter no máximo {ListRules.MaxItemsPerList} itens.");
        }

        var item = new ListItem(Id, snapshot, status, now);
        _items.Add(item);
        UpdatedAt = now;
        return item;
    }

    public ListItem? FindItem(Guid itemId) => _items.Find(i => i.Id == itemId);

    public bool RemoveItem(Guid itemId, DateTime now)
    {
        var removed = _items.RemoveAll(i => i.Id == itemId) > 0;
        if (removed)
        {
            UpdatedAt = now;
        }

        return removed;
    }

    /// <summary>Marks the list as changed (e.g. after one of its items was edited).</summary>
    public void Touch(DateTime now) => UpdatedAt = now;

    private void ApplyDetails(string name, string? description, DateTime now)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length is 0 or > ListRules.NameMaxLength)
        {
            throw new DomainValidationException("name", $"O nome da lista deve ter de 1 a {ListRules.NameMaxLength} caracteres.");
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > ListRules.DescriptionMaxLength })
        {
            throw new DomainValidationException("description", $"A descrição pode ter no máximo {ListRules.DescriptionMaxLength} caracteres.");
        }

        Name = trimmedName;
        NormalizedName = Normalize(trimmedName);
        Description = trimmedDescription;
        UpdatedAt = now;
    }
}
