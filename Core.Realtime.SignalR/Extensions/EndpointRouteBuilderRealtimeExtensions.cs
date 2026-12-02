using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Hubs;

namespace NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Extensions;

public static class EndpointRouteBuilderRealtimeExtensions
{
    /// <summary>
    /// Maps <see cref="RealtimeHub"/> at <paramref name="path"/>: only for signed-in users, and a connection closes when its token
    /// expires, so the client reconnects with a fresh one and the sign-in checks run again.
    /// </summary>
    public static HubEndpointConventionBuilder MapRealtimeHub(this IEndpointRouteBuilder endpoints, string path)
    {
        HubEndpointConventionBuilder hub = endpoints.MapHub<RealtimeHub>(path, options => options.CloseOnAuthenticationExpiration = true);
        hub.RequireAuthorization();
        return hub;
    }
}
