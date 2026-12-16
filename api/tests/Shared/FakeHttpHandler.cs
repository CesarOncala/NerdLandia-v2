using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace NerdLandia.Tests.Shared;

/// <summary>
/// In-memory HTTP backend for TMDb/IGDB/Twitch: routes are matched in registration order,
/// every request is recorded, and the whole backend can be switched "down".
/// </summary>
public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly List<(Func<RecordedRequest, bool> Match, Func<RecordedRequest, HttpResponseMessage> Respond)> _routes = [];

    public ConcurrentQueue<RecordedRequest> Requests { get; } = new();

    /// <summary>When true every request fails with <see cref="HttpRequestException"/> (simulates an outage).</summary>
    public bool Down { get; set; }

    public FakeHttpHandler On(Func<RecordedRequest, bool> match, Func<RecordedRequest, HttpResponseMessage> respond)
    {
        _routes.Add((match, respond));
        return this;
    }

    public FakeHttpHandler OnPath(string pathSuffix, string fixture, Func<RecordedRequest, bool>? extra = null) =>
        On(r => r.Path.EndsWith(pathSuffix, StringComparison.Ordinal) && (extra?.Invoke(r) ?? true), _ => Json(Fixtures.Read(fixture)));

    public int CountRequests(Func<RecordedRequest, bool> predicate) => Requests.Count(predicate);

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var recorded = new RecordedRequest(
            request.Method,
            request.RequestUri!,
            body,
            request.Headers.TryGetValues("Client-ID", out var clientIds) ? clientIds.FirstOrDefault() : null,
            request.Headers.Authorization?.Parameter);
        Requests.Enqueue(recorded);

        if (Down)
        {
            throw new HttpRequestException("Simulated outage.");
        }

        foreach (var (match, respond) in _routes)
        {
            if (match(recorded))
            {
                return respond(recorded);
            }
        }

        return Json("""{"status_message":"not found (fake)"}""", HttpStatusCode.NotFound);
    }

    // The HttpClientFactory disposes expired handler chains; this instance is shared across them.
    protected override void Dispose(bool disposing)
    {
    }
}

public sealed record RecordedRequest(HttpMethod Method, Uri Uri, string Body, string? ClientId, string? BearerToken)
{
    public string Path => Uri.AbsolutePath;

    public string Query => Uri.Query;

    public bool HasQuery(string key, string value) =>
        Query.Contains($"{key}={Uri.EscapeDataString(value)}", StringComparison.Ordinal);
}
