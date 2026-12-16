using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NerdLandia.Application.Common;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

public interface ITwitchTokenProvider
{
    ValueTask<string> GetTokenAsync(CancellationToken cancellationToken);

    /// <summary>Drops the cached token if it is still <paramref name="rejectedToken"/> (e.g. after a 401).</summary>
    void Invalidate(string rejectedToken);
}

/// <summary>
/// App access token from Twitch (OAuth client credentials), shared by every IGDB request.
/// Cached until shortly before it expires; a semaphore guarantees a single refresh at a time.
/// </summary>
internal sealed partial class TwitchTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<IgdbOptions> options,
    TimeProvider clock,
    ILogger<TwitchTokenProvider> logger) : ITwitchTokenProvider, IDisposable
{
    public const string HttpClientName = "twitch-auth";
    internal static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private volatile CachedToken? _current;

    public async ValueTask<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_current is { } cached && cached.IsValid(clock.GetUtcNow()))
        {
            return cached.Value;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_current is { } refreshed && refreshed.IsValid(clock.GetUtcNow()))
            {
                return refreshed.Value;
            }

            _current = await RequestTokenAsync(cancellationToken);
            return _current.Value;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public void Invalidate(string rejectedToken)
    {
        if (_current is { } cached && cached.Value == rejectedToken)
        {
            _current = null;
        }
    }

    public void Dispose() => _refreshLock.Dispose();

    private async Task<CachedToken> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var http = httpClientFactory.CreateClient(HttpClientName);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret,
            ["grant_type"] = "client_credentials",
        });

        try
        {
            using var response = await http.PostAsync(settings.TokenUrl, form, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new CatalogProviderException(IgdbClient.ProviderName, $"Twitch token endpoint answered {(int)response.StatusCode}.");
            }

            var payload = await response.Content.ReadFromJsonAsync<TwitchTokenResponse>(IgdbClient.Json, cancellationToken);
            if (string.IsNullOrWhiteSpace(payload?.AccessToken) || payload.ExpiresIn <= 0)
            {
                throw new CatalogProviderException(IgdbClient.ProviderName, "Twitch token endpoint returned an invalid payload.");
            }

            var lifetime = TimeSpan.FromSeconds(payload.ExpiresIn);
            var margin = lifetime > RefreshMargin * 2 ? RefreshMargin : lifetime / 2;
            var token = new CachedToken(payload.AccessToken, clock.GetUtcNow() + lifetime - margin);
            LogTokenRefreshed(token.RefreshAfter);
            return token;
        }
        catch (Exception ex) when (ProviderErrors.IsProviderFailure(ex, cancellationToken))
        {
            throw ProviderErrors.Wrap(IgdbClient.ProviderName, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Twitch app token refreshed; valid until {RefreshAfter:u}")]
    private partial void LogTokenRefreshed(DateTimeOffset refreshAfter);

    private sealed record CachedToken(string Value, DateTimeOffset RefreshAfter)
    {
        public bool IsValid(DateTimeOffset now) => now < RefreshAfter;
    }
}
