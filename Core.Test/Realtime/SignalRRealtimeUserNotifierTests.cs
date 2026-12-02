using Microsoft.AspNetCore.SignalR;
using Moq;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Hubs;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Services;
using Xunit;

namespace NetCoreBackend.NArchitecture.Core.Test.Realtime;

/// <summary>A signal goes to every connection of the given users, by name only; no users means nothing is sent.</summary>
public class SignalRRealtimeUserNotifierTests
{
    [Fact]
    public async Task TheSignal_GoesToTheGivenUsers_WithNoData()
    {
        var proxy = new Mock<IClientProxy>();
        var clients = new Mock<IHubClients>();
        clients.Setup(c => c.Users(It.IsAny<IReadOnlyList<string>>())).Returns(proxy.Object);
        var hub = new Mock<IHubContext<RealtimeHub>>();
        hub.Setup(h => h.Clients).Returns(clients.Object);

        await new SignalRRealtimeUserNotifier(hub.Object).SignalUsersAsync(["u1", "u2"], "notificationsChanged", CancellationToken.None);

        clients.Verify(c => c.Users(It.Is<IReadOnlyList<string>>(ids => ids.SequenceEqual(new[] { "u1", "u2" }))), Times.Once);
        proxy.Verify(p => p.SendCoreAsync("notificationsChanged", It.Is<object?[]>(args => args.Length == 0), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NoUsers_SendsNothing()
    {
        var hub = new Mock<IHubContext<RealtimeHub>>(MockBehavior.Strict);

        await new SignalRRealtimeUserNotifier(hub.Object).SignalUsersAsync([], "notificationsChanged", CancellationToken.None);

        hub.VerifyNoOtherCalls();
    }
}
