using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using NerdLandia.Api.Infrastructure;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Lists;

namespace NerdLandia.Api.Endpoints;

internal static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/api/catalog").WithTags("Catálogo");

        catalog.MapGet("/trending", async Task<Ok<TrendingResponse>> (string? type, ICatalogService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetTrendingAsync(type, ct)))
            .WithName("GetTrending")
            .WithSummary("Em alta (até 20 por tipo; 'all' intercala filmes, séries e jogos)")
            .ProducesValidationProblem();

        catalog.MapGet("/search", async Task<Ok<PagedResponse<CatalogItemDto>>> (string? q, string? type, int? page, ICatalogService service, CancellationToken ct) =>
                TypedResults.Ok(await service.SearchAsync(new SearchCatalogQuery(q, type, page), ct)))
            .WithName("SearchCatalog")
            .WithSummary("Busca em TMDb e IGDB")
            .ProducesValidationProblem();

        catalog.MapGet("/{type}/{sourceId:long}", async Task<Ok<CatalogDetailsDto>> (string type, long sourceId, ICatalogService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetDetailsAsync(type, sourceId, ct)))
            .WithName("GetCatalogDetails")
            .WithSummary("Detalhes com imagens, empresas, trailers e similares")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        catalog.MapGet("/{type}/{sourceId:long}/membership", async Task<Ok<IReadOnlyList<MembershipDto>>> (string type, long sourceId, ClaimsPrincipal user, IListService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetMembershipsAsync(user.GetUserId(), type, sourceId, ct)))
            .RequireAuthorization()
            .WithName("GetCatalogMembership")
            .WithSummary("Em quais listas do usuário o item está");

        return app;
    }
}
