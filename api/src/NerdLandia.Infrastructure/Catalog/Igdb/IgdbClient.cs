using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NerdLandia.Application.Common;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>Typed HttpClient for IGDB v4 (Apicalypse queries sent as POST bodies).</summary>
internal sealed class IgdbClient(HttpClient http)
{
    public const string ProviderName = "IGDB";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async Task<IReadOnlyList<T>> QueryAsync<T>(string endpoint, string query, CancellationToken cancellationToken)
    {
        try
        {
            using var content = new StringContent(query, Encoding.UTF8, "text/plain");
            using var response = await http.PostAsync(endpoint, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new CatalogProviderException(ProviderName, $"IGDB answered {(int)response.StatusCode} for '{endpoint}'.");
            }

            return await response.Content.ReadFromJsonAsync<List<T>>(Json, cancellationToken) ?? [];
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex, cancellationToken))
        {
            throw ProviderErrors.Wrap(ProviderName, ex);
        }
    }
}
