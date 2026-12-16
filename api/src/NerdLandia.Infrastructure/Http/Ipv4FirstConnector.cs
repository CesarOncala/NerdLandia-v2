using System.Net;
using System.Net.Sockets;

namespace NerdLandia.Infrastructure.Http;

/// <summary>
/// <see cref="SocketsHttpHandler.ConnectCallback"/> that tries IPv4 addresses before IPv6.
/// Some home networks advertise IPv6 but have no working route to TMDb; the default
/// resolver order then hangs until the OS gives up. Each address gets its own short timeout.
/// </summary>
public static class Ipv4FirstConnector
{
    public static TimeSpan PerAddressTimeout { get; set; } = TimeSpan.FromSeconds(4);

    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var endpoint = context.DnsEndPoint;
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, cancellationToken);
        var ordered = OrderAddresses(addresses);
        if (ordered.Count == 0)
        {
            throw new SocketException((int)SocketError.HostNotFound);
        }

        Exception? lastError = null;
        foreach (var address in ordered)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            using var attemptTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptTimeout.CancelAfter(PerAddressTimeout);
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, endpoint.Port), attemptTimeout.Token);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                lastError = ex;
                socket.Dispose();
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw new HttpRequestException($"Could not connect to {endpoint.Host}:{endpoint.Port}.", lastError);
    }

    /// <summary>IPv4 first (resolver order preserved inside each family), then IPv6.</summary>
    public static IReadOnlyList<IPAddress> OrderAddresses(IEnumerable<IPAddress> addresses) =>
        [.. addresses
            .Where(a => a.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6)
            .OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1)];

    public static SocketsHttpHandler CreateHandler() => new()
    {
        ConnectCallback = ConnectAsync,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        AutomaticDecompression = DecompressionMethods.All,
    };
}
