using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Lists;

public interface IListService
{
    Task<IReadOnlyList<UserListSummaryDto>> GetListsAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<UserListSummaryDto> CreateListAsync(Guid ownerId, SaveListRequest request, CancellationToken cancellationToken);

    Task<UserListDetailsDto> GetListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken);

    Task<UserListSummaryDto> UpdateListAsync(Guid ownerId, Guid listId, SaveListRequest request, CancellationToken cancellationToken);

    Task DeleteListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken);

    Task<ListItemDto> AddItemAsync(Guid ownerId, Guid listId, AddListItemRequest request, CancellationToken cancellationToken);

    Task<ListItemDto> PatchItemAsync(Guid ownerId, Guid listId, Guid itemId, PatchListItemRequest request, CancellationToken cancellationToken);

    Task DeleteItemAsync(Guid ownerId, Guid listId, Guid itemId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MembershipDto>> GetMembershipsAsync(Guid ownerId, string type, long sourceId, CancellationToken cancellationToken);
}

/// <summary>
/// List use cases. Every query is filtered by owner, so another user's list is indistinguishable
/// from a missing one (always 404).
/// </summary>
public sealed class ListService(
    IAppDbContext db,
    ICatalogService catalog,
    IValidator<SaveListRequest> saveValidator,
    IValidator<AddListItemRequest> addItemValidator,
    IValidator<PatchListItemRequest> patchValidator,
    TimeProvider clock) : IListService
{
    private const string ListNotFound = "Lista não encontrada.";
    private const string ItemNotFound = "Item não encontrado na lista.";

    public async Task<IReadOnlyList<UserListSummaryDto>> GetListsAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Lists
            .AsNoTracking()
            .Where(l => l.OwnerId == ownerId)
            .OrderBy(l => l.Kind == ListKind.Favorites ? 0 : 1)
            .ThenByDescending(l => l.UpdatedAt)
            .Select(l => new UserListSummaryDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                Kind = l.Kind,
                ItemCount = l.Items.Count,
                CoverUrls = l.Items
                    .Where(i => i.PosterUrl != null)
                    .OrderByDescending(i => i.AddedAt)
                    .Select(i => i.PosterUrl!)
                    .Take(UserListSummaryDto.MaxCovers)
                    .ToList(),
                UpdatedAt = l.UpdatedAt,
            })
            .ToListAsync(cancellationToken);

    public async Task<UserListSummaryDto> CreateListAsync(Guid ownerId, SaveListRequest request, CancellationToken cancellationToken)
    {
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var existing = await db.Lists.CountAsync(l => l.OwnerId == ownerId, cancellationToken);
        await EnsureNameIsFreeAsync(ownerId, request.Name!, exceptListId: null, cancellationToken);

        var list = UserList.CreateCustom(ownerId, request.Name!, request.Description, existing, Now);
        db.Lists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return ToSummary(list);
    }

    public async Task<UserListDetailsDto> GetListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken)
    {
        var list = await db.Lists
            .AsNoTracking()
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == listId && l.OwnerId == ownerId, cancellationToken)
            ?? throw new NotFoundException(ListNotFound);

        var items = list.Items.OrderByDescending(i => i.AddedAt).ToList();
        return new UserListDetailsDto
        {
            Id = list.Id,
            Name = list.Name,
            Description = list.Description,
            Kind = list.Kind,
            ItemCount = items.Count,
            CoverUrls = Covers(items),
            UpdatedAt = list.UpdatedAt,
            Items = [.. items.Select(ListItemDto.From)],
        };
    }

    public async Task<UserListSummaryDto> UpdateListAsync(Guid ownerId, Guid listId, SaveListRequest request, CancellationToken cancellationToken)
    {
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);
        var list = await LoadOwnedListAsync(ownerId, listId, includeItems: true, cancellationToken);
        await EnsureNameIsFreeAsync(ownerId, request.Name!, list.Id, cancellationToken);

        list.UpdateDetails(request.Name!, request.Description, Now);
        await db.SaveChangesAsync(cancellationToken);
        return ToSummary(list);
    }

    public async Task DeleteListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken)
    {
        var list = await LoadOwnedListAsync(ownerId, listId, includeItems: false, cancellationToken);
        list.EnsureCanBeDeleted();
        db.Lists.Remove(list);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ListItemDto> AddItemAsync(Guid ownerId, Guid listId, AddListItemRequest request, CancellationToken cancellationToken)
    {
        await addItemValidator.ValidateAndThrowAsync(request, cancellationToken);
        var catalogId = CatalogId.Parse(request.CatalogId!);

        var list = await LoadOwnedListAsync(ownerId, listId, includeItems: true, cancellationToken);
        if (list.Contains(catalogId))
        {
            throw new ConflictException("item_already_in_list", "Este item já está na lista.");
        }

        var snapshot = await catalog.GetSnapshotAsync(catalogId, cancellationToken);
        var item = list.AddItem(snapshot, request.Status ?? ListItemStatus.Planned, Now);
        db.ListItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return ListItemDto.From(item);
    }

    public async Task<ListItemDto> PatchItemAsync(Guid ownerId, Guid listId, Guid itemId, PatchListItemRequest request, CancellationToken cancellationToken)
    {
        await patchValidator.ValidateAndThrowAsync(request, cancellationToken);
        var list = await LoadOwnedListAsync(ownerId, listId, includeItems: true, cancellationToken);
        var item = list.FindItem(itemId) ?? throw new NotFoundException(ItemNotFound);

        var now = Now;
        if (request.Status.HasValue)
        {
            item.ChangeStatus(request.Status.Value!.Value, now);
        }

        if (request.Rating.HasValue)
        {
            item.Rate(request.Rating.Value, now);
        }

        if (request.Review.HasValue)
        {
            item.WriteReview(request.Review.Value, now);
        }

        if (request.Progress.HasValue)
        {
            item.SetProgress(request.Progress.Value, now);
        }

        list.Touch(now);
        await db.SaveChangesAsync(cancellationToken);
        return ListItemDto.From(item);
    }

    public async Task DeleteItemAsync(Guid ownerId, Guid listId, Guid itemId, CancellationToken cancellationToken)
    {
        var list = await LoadOwnedListAsync(ownerId, listId, includeItems: true, cancellationToken);
        var item = list.FindItem(itemId) ?? throw new NotFoundException(ItemNotFound);
        list.RemoveItem(item.Id, Now);
        db.ListItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MembershipDto>> GetMembershipsAsync(Guid ownerId, string type, long sourceId, CancellationToken cancellationToken)
    {
        if (!MediaTypes.TryParse(type, out var mediaType) || sourceId <= 0)
        {
            throw RequestValidationException.For("catalogId", "Identificador de catálogo inválido.");
        }

        var catalogId = new CatalogId(mediaType, sourceId);
        return await (
                from item in db.ListItems.AsNoTracking()
                join list in db.Lists.AsNoTracking() on item.ListId equals list.Id
                where list.OwnerId == ownerId && item.CatalogId == catalogId
                orderby list.Kind == ListKind.Favorites ? 0 : 1, list.Name
                select new MembershipDto(list.Id, list.Name, item.Id, item.Status))
            .ToListAsync(cancellationToken);
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<UserList> LoadOwnedListAsync(Guid ownerId, Guid listId, bool includeItems, CancellationToken cancellationToken)
    {
        var query = db.Lists.Where(l => l.Id == listId && l.OwnerId == ownerId);
        if (includeItems)
        {
            query = query.Include(l => l.Items);
        }

        return await query.FirstOrDefaultAsync(cancellationToken) ?? throw new NotFoundException(ListNotFound);
    }

    private async Task EnsureNameIsFreeAsync(Guid ownerId, string name, Guid? exceptListId, CancellationToken cancellationToken)
    {
        var normalized = UserList.Normalize(name);
        var taken = await db.Lists.AnyAsync(
            l => l.OwnerId == ownerId && l.NormalizedName == normalized && l.Id != exceptListId,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("list_name_taken", "Você já tem uma lista com esse nome.");
        }
    }

    private static UserListSummaryDto ToSummary(UserList list)
    {
        var items = list.Items.OrderByDescending(i => i.AddedAt).ToList();
        return new UserListSummaryDto
        {
            Id = list.Id,
            Name = list.Name,
            Description = list.Description,
            Kind = list.Kind,
            ItemCount = items.Count,
            CoverUrls = Covers(items),
            UpdatedAt = list.UpdatedAt,
        };
    }

    private static List<string> Covers(IEnumerable<ListItem> itemsNewestFirst) =>
        [.. itemsNewestFirst.Where(i => i.PosterUrl is not null).Select(i => i.PosterUrl!).Take(UserListSummaryDto.MaxCovers)];
}
