using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace NerdLandia.Infrastructure.Catalog.Igdb;

/// <summary>Adds <c>Client-ID</c> and the Twitch bearer token; on 401 refreshes the token and retries once.</summary>
internal sealed class IgdbAuthHandler(ITwitchTokenProvider tokens, IOptions<IgdbOptions> options) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove("Client-ID");
        request.Headers.Add("Client-ID", options.Value.ClientId);

        var token = await tokens.GetTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();
        tokens.Invalidate(token);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetTokenAsync(cancellationToken));
        return await base.SendAsync(request, cancellationToken);
    }
}
