using System.Text.Json;
using NerdLandia.Application.Common;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace NerdLandia.Infrastructure.Catalog;

internal static class ProviderErrors
{
    /// <summary>True for transport, timeout, circuit-breaker and payload errors (not for caller cancellation).</summary>
    public static bool IsProviderFailure(Exception ex, CancellationToken cancellationToken) => ex switch
    {
        CatalogProviderException => false,
        HttpRequestException or TimeoutRejectedException or BrokenCircuitException or JsonException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        _ => false,
    };

    public static CatalogProviderException Wrap(string provider, Exception ex) =>
        new(provider, $"{provider} request failed: {ex.GetType().Name}.", ex);
}
