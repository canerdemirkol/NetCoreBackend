# Core.Realtime

The real-time signal abstraction: tell a set of signed-in users that something changed. A signal has a name and **no data**; the client
then reads what changed through its normal, authorized requests. Nothing about the content travels over the connection, a message bus
or a proxy, texts stay in the reader's language, and deleted data is never left in a message.

This package has no ASP.NET Core dependency, so an application layer can send signals. The SignalR implementation is in
`Core.Realtime.SignalR`.

## Installation

```
dotnet add package NetCoreBackend.NArchitecture.Core.Realtime
```

## Usage

```csharp
public class OrderShippedHandler(IRealtimeUserNotifier realtime)
{
    // After the change is committed: a signal before the commit would make clients read data that is not there yet.
    public Task NotifyAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct) =>
        realtime.SignalUsersAsync(userIds.Select(id => id.ToString()).ToList(), "ordersChanged", ct);
}
```

`SignalUsersAsync` sends to every connection the users have open; an empty list sends nothing. Delivery is best effort: keep a way for
clients to catch up (polling, or reading again when they reconnect), and decide in the application whether a failed send is logged or
ignored.
