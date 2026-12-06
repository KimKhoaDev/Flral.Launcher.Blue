using System;
using System.Net;
using System.Net.Http;

namespace Flarial.Runtime.Services;

static partial class HttpService
{
    static readonly HttpClient s_client = new(new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
        MaxConnectionsPerServer = 16,
        EnableMultipleHttp2Connections = true,
        ConnectTimeout = TimeSpan.FromSeconds(10)
    }, true);

    const int s_length = 65536;
}
