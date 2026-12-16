using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using NerdLandia.Api.Infrastructure;
using NerdLandia.Application.Lists;

namespace NerdLandia.Api.Endpoints;

internal static class ListEndpoints
{
    public static IEndpointRouteBuilder MapListEndpoints(this IEndpointRouteBuilder app)
    {
        var lists = app.MapGroup("/api/lists").WithTags("Listas").RequireAuthorization();

        lists.MapGet("/", async Task<Ok<IReadOnlyList<UserListSummaryDto>>> (ClaimsPrincipal user, IListService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetListsAsync(user.GetUserId(), ct)))
            .WithName("GetLists")
            .WithSummary("Listas do usuário (Favoritos primeiro)");

        lists.MapPost("/", async Task<Created<UserListSummaryDto>> (SaveListRequest request, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
            {
                var list = await service.CreateListAsync(user.GetUserId(), request, ct);
                return TypedResults.Created($"/api/lists/{list.Id}", list);
            })
            .WithName("CreateList")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        lists.MapGet("/{listId:guid}", async Task<Ok<UserListDetailsDto>> (Guid listId, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetListAsync(user.GetUserId(), listId, ct)))
            .WithName("GetList")
            .ProducesProblem(StatusCodes.Status404NotFound);

        lists.MapPut("/{listId:guid}", async Task<Ok<UserListSummaryDto>> (Guid listId, SaveListRequest request, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateListAsync(user.GetUserId(), listId, request, ct)))
            .WithName("UpdateList")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        lists.MapDelete("/{listId:guid}", async Task<NoContent> (Guid listId, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
            {
                await service.DeleteListAsync(user.GetUserId(), listId, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteList")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        lists.MapPost("/{listId:guid}/items", async Task<Created<ListItemDto>> (Guid listId, AddListItemRequest request, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
            {
                var item = await service.AddItemAsync(user.GetUserId(), listId, request, ct);
                return TypedResults.Created($"/api/lists/{listId}/items/{item.Id}", item);
            })
            .WithName("AddListItem")
            .WithSummary("Adiciona um item do catálogo (título e imagens vêm do catálogo)")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        lists.MapPatch("/{listId:guid}/items/{itemId:guid}", async Task<Ok<ListItemDto>> (Guid listId, Guid itemId, PatchListItemRequest request, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
                TypedResults.Ok(await service.PatchItemAsync(user.GetUserId(), listId, itemId, request, ct)))
            .WithName("PatchListItem")
            .WithSummary("Atualiza status, nota, resenha e progresso (só os campos enviados; null limpa)")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        lists.MapDelete("/{listId:guid}/items/{itemId:guid}", async Task<NoContent> (Guid listId, Guid itemId, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
            {
                await service.DeleteItemAsync(user.GetUserId(), listId, itemId, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteListItem")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
