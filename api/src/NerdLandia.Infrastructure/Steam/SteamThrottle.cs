using System.Threading.RateLimiting;

namespace NerdLandia.Infrastructure.Steam;

/// <summary>
/// Shared budget for Steam calls. The store tolerates roughly 200 requests per 5 minutes per IP, so the API keeps
/// below that and fails fast (the part becomes null and is not cached) instead of risking a temporary ban.
/// Concurrency is capped too, so a burst of page views does not fan out into dozens of parallel calls.
/// </summary>
internal sealed class SteamThrottle : IAsyncDisposable
{
    public const int RequestsPerWindow = 150;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    public const int MaxConcurrency = 4;

    private readonly SlidingWindowRateLimiter _rate = new(new SlidingWindowRateLimiterOptions
    {
        PermitLimit = RequestsPerWindow,
        Window = Window,
        SegmentsPerWindow = 10,
        QueueLimit = 0,
        AutoReplenishment = true,
    });

    private readonly SemaphoreSlim _concurrency = new(MaxConcurrency, MaxConcurrency);

    /// <exception cref="HttpRequestException">The request budget is exhausted.</exception>
    public async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> call, CancellationToken cancellationToken)
    {
        using var lease = _rate.AttemptAcquire();
        if (!lease.IsAcquired)
        {
            throw new HttpRequestException("Steam request budget exhausted; skipping the call.");
        }

        await _concurrency.WaitAsync(cancellationToken);
        try
        {
            return await call(cancellationToken);
        }
        finally
        {
            _concurrency.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _rate.DisposeAsync();
        _concurrency.Dispose();
    }
}
