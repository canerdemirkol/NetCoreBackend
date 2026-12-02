using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using NetCoreBackend.NArchitecture.Core.Realtime.Abstractions;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Services;

namespace NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Extensions;

public static class ServiceCollectionRealtimeExtensions
{
    // Clients only listen: the hub has no methods to call, so nothing larger than a handshake or a ping comes in.
    private const long MaximumClientMessageBytes = 1024;

    /// <summary>
    /// Registers SignalR for signals and <see cref="IRealtimeUserNotifier"/>. Returns the SignalR builder, so the application can add a
    /// backplane when it runs several instances (for example a Redis backplane with a channel prefix that names the environment).
    /// </summary>
    public static ISignalRServerBuilder AddRealtimeSignals(this IServiceCollection services)
    {
        ISignalRServerBuilder signalR = services.AddSignalR(options => options.MaximumReceiveMessageSize = MaximumClientMessageBytes);
        services.AddSingleton<IRealtimeUserNotifier, SignalRRealtimeUserNotifier>();
        return signalR;
    }
}
