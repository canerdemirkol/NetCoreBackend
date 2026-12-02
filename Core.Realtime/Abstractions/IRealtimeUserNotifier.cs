namespace NetCoreBackend.NArchitecture.Core.Realtime.Abstractions;

/// <summary>
/// Tells signed-in users that something changed, on every connection they have open. A signal carries a name and no data: the client
/// reads what changed through its normal, authorized requests, so nothing about the content travels over the connection, a message
/// bus or a proxy. Which events signal whom is the application's policy.
/// </summary>
public interface IRealtimeUserNotifier
{
    /// <param name="userIds">The users' identifiers as the token's name identifier carries them; empty sends nothing.</param>
    /// <param name="signal">The client method name the users' connections receive.</param>
    Task SignalUsersAsync(IReadOnlyCollection<string> userIds, string signal, CancellationToken cancellationToken);
}
