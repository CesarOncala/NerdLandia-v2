using System.Net;
using NerdLandia.Infrastructure.Http;

namespace NerdLandia.UnitTests.Infrastructure;

public class Ipv4FirstConnectorTests
{
    [Fact]
    public void Orders_ipv4_before_ipv6_preserving_resolver_order()
    {
        IPAddress[] resolved =
        [
            IPAddress.Parse("2600:9000:2000::1"),
            IPAddress.Parse("13.224.1.1"),
            IPAddress.Parse("2600:9000:2000::2"),
            IPAddress.Parse("13.224.1.2"),
        ];

        Ipv4FirstConnector.OrderAddresses(resolved).Select(a => a.ToString())
            .ShouldBe(["13.224.1.1", "13.224.1.2", "2600:9000:2000::1", "2600:9000:2000::2"]);
    }

    [Fact]
    public void Creates_handler_with_custom_connect_callback()
    {
        using var handler = Ipv4FirstConnector.CreateHandler();

        handler.ConnectCallback.ShouldNotBeNull();
        handler.ConnectTimeout.ShouldBe(TimeSpan.FromSeconds(10));
        handler.PooledConnectionLifetime.ShouldBe(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task Connects_to_a_local_listener()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using var handler = Ipv4FirstConnector.CreateHandler();
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) };
            var accept = listener.AcceptTcpClientAsync();

            _ = client.GetAsync($"http://localhost:{port}/");
            using var server = await accept;

            server.Connected.ShouldBeTrue();
        }
        finally
        {
            listener.Stop();
        }
    }
}
