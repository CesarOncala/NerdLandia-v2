namespace NerdLandia.Application.Abstractions;

/// <summary>
/// Port for machine translation. Implementations may throw on any failure (HTTP error, timeout,
/// unexpected payload); <see cref="Catalog.CatalogTranslator"/> turns failures into "keep the original text".
/// </summary>
public interface ITextTranslator
{
    Task<TranslatedText> TranslateAsync(string text, string targetLanguage, CancellationToken cancellationToken);
}

/// <param name="DetectedLanguage">Source language detected by the service (e.g. "en"), when it reports one.</param>
public sealed record TranslatedText(string Text, string? DetectedLanguage);
