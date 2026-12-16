using System.Text;
using System.Text.Json;
using NerdLandia.Application.Abstractions;

namespace NerdLandia.Infrastructure.Translation;

/// <summary>Caps concurrent calls to the translation endpoint (shared by every request).</summary>
internal sealed class TranslationThrottle : IDisposable
{
    public const int MaxConcurrency = 4;

    public SemaphoreSlim Gate { get; } = new(MaxConcurrency, MaxConcurrency);

    public void Dispose() => Gate.Dispose();
}

/// <summary>
/// Client for the unofficial, unauthenticated Google Translate "gtx" endpoint
/// (<c>translate.googleapis.com/translate_a/single?client=gtx</c>), the same one used by the
/// <c>translate-google-api</c> npm package. It can rate-limit or change without notice; see ADR 0005.
/// The text goes in a form-encoded POST body (no URL length limit, nothing sensitive in logged URLs).
/// </summary>
internal sealed class GoogleTranslateClient(HttpClient http, TranslationThrottle throttle) : ITextTranslator
{
    public const string BaseUrl = "https://translate.googleapis.com/";
    public const int MaxChunkLength = 4500;

    public async Task<TranslatedText> TranslateAsync(string text, string targetLanguage, CancellationToken cancellationToken)
    {
        var translated = new StringBuilder(text.Length + 32);
        string? detected = null;
        foreach (var chunk in Split(text, MaxChunkLength))
        {
            var part = await TranslateChunkAsync(chunk, targetLanguage, cancellationToken);
            translated.Append(part.Text);
            detected ??= part.DetectedLanguage;
        }

        return new TranslatedText(translated.ToString(), detected);
    }

    private async Task<TranslatedText> TranslateChunkAsync(string chunk, string targetLanguage, CancellationToken cancellationToken)
    {
        await throttle.Gate.WaitAsync(cancellationToken);
        try
        {
            var url = $"translate_a/single?client=gtx&sl=auto&tl={Uri.EscapeDataString(targetLanguage)}&dt=t";
            using var body = new FormUrlEncodedContent([new KeyValuePair<string, string>("q", chunk)]);
            using var response = await http.PostAsync(url, body, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return Parse(json);
        }
        finally
        {
            throttle.Gate.Release();
        }
    }

    /// <summary>
    /// Response shape: <c>[[["translated","original",...], ...], null, "en", ...]</c>.
    /// Element 0 holds the segments (segment[0] is the translated text); element 2 the detected source language.
    /// </summary>
    internal static TranslatedText Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0 || root[0].ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Unexpected translation payload.");
        }

        var text = new StringBuilder();
        foreach (var segment in root[0].EnumerateArray())
        {
            if (segment.ValueKind == JsonValueKind.Array && segment.GetArrayLength() > 0 && segment[0].ValueKind == JsonValueKind.String)
            {
                text.Append(segment[0].GetString());
            }
        }

        if (text.Length == 0)
        {
            throw new JsonException("Translation payload has no text segments.");
        }

        var detected = root.GetArrayLength() > 2 && root[2].ValueKind == JsonValueKind.String ? root[2].GetString() : null;
        return new TranslatedText(text.ToString(), detected);
    }

    /// <summary>Splits long texts at paragraph, sentence or word boundaries so every chunk stays under <paramref name="max"/>.</summary>
    internal static IEnumerable<string> Split(string text, int max)
    {
        var start = 0;
        while (text.Length - start > max)
        {
            var window = text.AsSpan(start, max);
            var cut = LastBoundary(window);
            yield return text.Substring(start, cut);
            start += cut;
        }

        if (start < text.Length)
        {
            yield return text[start..];
        }
    }

    private static int LastBoundary(ReadOnlySpan<char> window)
    {
        foreach (var separator in (ReadOnlySpan<string>)["\n", ". ", " "])
        {
            var index = window.LastIndexOf(separator, StringComparison.Ordinal);
            if (index > window.Length / 2)
            {
                return index + separator.Length;
            }
        }

        return window.Length;
    }
}
