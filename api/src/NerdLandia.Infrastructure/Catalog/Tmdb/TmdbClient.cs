using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace NerdLandia.Infrastructure.Catalog.Tmdb;

/// <summary>Typed HttpClient for TMDb v3. Adds the API key and maps failures to <see cref="Application.Common.CatalogProviderException"/>.</summary>
internal sealed class TmdbClient(HttpClient http, IOptions<TmdbOptions> options)
{
    public const string ProviderName = "TMDb";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    /// <returns>The payload, or <c>null</c> on 404.</returns>
    public async Task<T?> GetAsync<T>(string path, IReadOnlyDictionary<string, string?> query, CancellationToken cancellationToken)
        where T : class
    {
        var url = BuildUrl(path, query, options.Value.ApiKey);
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new Application.Common.CatalogProviderException(ProviderName, $"TMDb answered {(int)response.StatusCode} for '{path}'.");
            }

            return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken)
                ?? throw new JsonException("Empty TMDb payload.");
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex, cancellationToken))
        {
            throw ProviderErrors.Wrap(ProviderName, ex);
        }
    }

    internal static string BuildUrl(string path, IReadOnlyDictionary<string, string?> query, string apiKey)
    {
        var builder = new StringBuilder(path.TrimStart('/')).Append('?');
        foreach (var (key, value) in query)
        {
            if (value is not null)
            {
                builder.Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value)).Append('&');
            }
        }

        return builder.Append("api_key=").Append(Uri.EscapeDataString(apiKey)).ToString();
    }
}
