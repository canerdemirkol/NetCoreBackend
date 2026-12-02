using Microsoft.AspNetCore.SignalR;
using NetCoreBackend.NArchitecture.Core.Realtime.Abstractions;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Hubs;

namespace NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Services;

/// <summary>
/// Sends signals through <see cref="RealtimeHub"/> to every connection of the named users (SignalR's user id: the token's name
/// identifier). A failed send is the caller's to handle: delivery is best effort and the application decides how to log it.
/// </summary>
public sealed class SignalRRealtimeUserNotifier(IHubContext<RealtimeHub> hub) : IRealtimeUserNotifier
{
    public Task SignalUsersAsync(IReadOnlyCollection<string> userIds, string signal, CancellationToken cancellationToken) =>
        userIds.Count == 0 ? Task.CompletedTask : hub.Clients.Users(userIds.ToList()).SendCoreAsync(signal, [], cancellationToken);
}
