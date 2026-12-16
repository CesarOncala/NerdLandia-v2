using FluentValidation;
using NerdLandia.Domain.Catalog;

namespace NerdLandia.Application.Catalog;

public sealed record SearchCatalogQuery(string? Q, string? Type, int? Page);

public static class CatalogTypeFilter
{
    public const string All = "all";

    /// <summary>Parses <c>all|movie|tv|game</c>; <c>null</c>/empty means <c>all</c>. On success, <paramref name="type"/> is <c>null</c> for "all".</summary>
    public static bool TryParse(string? value, out MediaType? type)
    {
        type = null;
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Equals(All, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (MediaTypes.TryParse(value, out var parsed))
        {
            type = parsed;
            return true;
        }

        return false;
    }
}

public sealed class SearchCatalogQueryValidator : AbstractValidator<SearchCatalogQuery>
{
    public const int MaxPage = 500;

    public SearchCatalogQueryValidator()
    {
        RuleFor(x => x.Q)
            .Must(q => q?.Trim().Length is >= 2 and <= 100)
            .WithMessage("A busca deve ter de 2 a 100 caracteres.")
            .OverridePropertyName("q");

        RuleFor(x => x.Type)
            .Must(t => CatalogTypeFilter.TryParse(t, out _))
            .WithMessage("Tipo inválido. Use all, movie, tv ou game.")
            .OverridePropertyName("type");

        RuleFor(x => x.Page)
            .InclusiveBetween(1, MaxPage)
            .When(x => x.Page.HasValue)
            .WithMessage($"A página deve estar entre 1 e {MaxPage}.")
            .OverridePropertyName("page");
    }
}
