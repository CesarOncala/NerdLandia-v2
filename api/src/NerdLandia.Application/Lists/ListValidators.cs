using FluentValidation;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Lists;

public sealed class SaveListRequestValidator : AbstractValidator<SaveListRequest>
{
    public SaveListRequestValidator()
    {
        RuleFor(x => x.Name)
            .Must(n => n?.Trim().Length is >= 1 and <= ListRules.NameMaxLength)
            .WithMessage($"O nome da lista deve ter de 1 a {ListRules.NameMaxLength} caracteres.")
            .OverridePropertyName("name");

        RuleFor(x => x.Description)
            .Must(d => d is null || d.Trim().Length <= ListRules.DescriptionMaxLength)
            .WithMessage($"A descrição pode ter no máximo {ListRules.DescriptionMaxLength} caracteres.")
            .OverridePropertyName("description");
    }
}

public sealed class AddListItemRequestValidator : AbstractValidator<AddListItemRequest>
{
    public AddListItemRequestValidator()
    {
        RuleFor(x => x.CatalogId)
            .Must(id => CatalogId.TryParse(id, out _))
            .WithMessage("catalogId inválido. Formato esperado: movie:155, tv:1399 ou game:1020.")
            .OverridePropertyName("catalogId");

        RuleFor(x => x.Status)
            .IsInEnum()
            .When(x => x.Status.HasValue)
            .WithMessage("Status inválido.")
            .OverridePropertyName("status");
    }
}

public sealed class PatchListItemRequestValidator : AbstractValidator<PatchListItemRequest>
{
    public PatchListItemRequestValidator()
    {
        RuleFor(x => x.Status.Value)
            .NotNull().WithMessage("Status não pode ser nulo.")
            .IsInEnum().WithMessage("Status inválido.")
            .When(x => x.Status.HasValue)
            .OverridePropertyName("status");

        RuleFor(x => x.Rating.Value)
            .InclusiveBetween(ListRules.RatingMin, ListRules.RatingMax)
            .When(x => x.Rating.HasValue && x.Rating.Value.HasValue)
            .WithMessage($"A nota deve ser de {ListRules.RatingMin} a {ListRules.RatingMax} estrelas.")
            .OverridePropertyName("rating");

        RuleFor(x => x.Review.Value)
            .Must(r => r is null || r.Trim().Length <= ListRules.ReviewMaxLength)
            .When(x => x.Review.HasValue)
            .WithMessage($"A resenha pode ter no máximo {ListRules.ReviewMaxLength} caracteres.")
            .OverridePropertyName("review");

        RuleFor(x => x.Progress.Value)
            .GreaterThanOrEqualTo(0)
            .When(x => x.Progress.HasValue && x.Progress.Value.HasValue)
            .WithMessage("O progresso não pode ser negativo.")
            .OverridePropertyName("progress");
    }
}
