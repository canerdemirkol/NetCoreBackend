using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Hubs;

/// <summary>
/// The one hub real-time signals go through: server to client only. It has no methods a client can call, so a connection can do nothing
/// but listen, and only a signed-in user can open one. Users are addressed by the token's name identifier.
/// </summary>
[Authorize]
public sealed class RealtimeHub : Hub;
