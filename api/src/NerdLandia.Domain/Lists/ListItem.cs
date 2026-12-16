using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Common;

namespace NerdLandia.Domain.Lists;

public sealed class ListItem
{
    private ListItem()
    {
        Title = string.Empty;
        Genres = [];
    }

    internal ListItem(Guid listId, CatalogSnapshot snapshot, ListItemStatus status, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(snapshot.Title))
        {
            throw new DomainValidationException("title", "O título do item é obrigatório.");
        }

        EnsureValidStatus(status);

        Id = Guid.CreateVersion7(now);
        ListId = listId;
        CatalogId = snapshot.CatalogId;
        Type = snapshot.CatalogId.Type;
        Title = Truncate(snapshot.Title.Trim(), ListRules.TitleMaxLength);
        PosterUrl = LimitUrl(snapshot.PosterUrl);
        BackdropUrl = LimitUrl(snapshot.BackdropUrl);
        ReleaseYear = snapshot.ReleaseYear;
        Genres = [.. snapshot.Genres.Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().Take(ListRules.MaxGenresPerItem)];
        Status = status;
        AddedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid ListId { get; private set; }

    public CatalogId CatalogId { get; private set; }

    public MediaType Type { get; private set; }

    public string Title { get; private set; }

    public string? PosterUrl { get; private set; }

    public string? BackdropUrl { get; private set; }

    public int? ReleaseYear { get; private set; }

    /// <summary>Genres copied from the catalog; used for statistics.</summary>
    public List<string> Genres { get; private set; }

    public ListItemStatus Status { get; private set; }

    public int? Rating { get; private set; }

    public string? Review { get; private set; }

    public int? Progress { get; private set; }

    public DateTime AddedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public void ChangeStatus(ListItemStatus status, DateTime now)
    {
        EnsureValidStatus(status);
        Status = status;
        UpdatedAt = now;
    }

    /// <summary>Sets a 1-5 star rating, or clears it with <c>null</c>.</summary>
    public void Rate(int? rating, DateTime now)
    {
        if (rating is < ListRules.RatingMin or > ListRules.RatingMax)
        {
            throw new DomainValidationException("rating", $"A nota deve ser de {ListRules.RatingMin} a {ListRules.RatingMax} estrelas.");
        }

        Rating = rating;
        UpdatedAt = now;
    }

    /// <summary>Sets the review text (blank clears it).</summary>
    public void WriteReview(string? review, DateTime now)
    {
        var normalized = string.IsNullOrWhiteSpace(review) ? null : review.Trim();
        if (normalized is { Length: > ListRules.ReviewMaxLength })
        {
            throw new DomainValidationException("review", $"A resenha pode ter no máximo {ListRules.ReviewMaxLength} caracteres.");
        }

        Review = normalized;
        UpdatedAt = now;
    }

    /// <summary>Episodes watched or hours played; <c>null</c> clears it.</summary>
    public void SetProgress(int? progress, DateTime now)
    {
        if (progress is < 0)
        {
            throw new DomainValidationException("progress", "O progresso não pode ser negativo.");
        }

        Progress = progress;
        UpdatedAt = now;
    }

    private static void EnsureValidStatus(ListItemStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainValidationException("status", "Status inválido.");
        }
    }

    private static string? LimitUrl(string? url) =>
        string.IsNullOrWhiteSpace(url) || url.Length > ListRules.UrlMaxLength ? null : url;

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
