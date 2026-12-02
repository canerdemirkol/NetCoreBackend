# Core.Realtime.SignalR

SignalR implementation of `Core.Realtime`: one server-to-client hub (`RealtimeHub`, no client-callable methods, signed-in users only), a
sender (`IRealtimeUserNotifier`) that addresses users by the token's name identifier, and the reader for the access token a browser
WebSocket sends in the query string, on the hub path only.

## Installation

```
dotnet add package NetCoreBackend.NArchitecture.Core.Realtime.SignalR
```

## Program.cs

```csharp
const string HubPath = "/api/hubs/notifications";

// 1. JWT bearer: a WebSocket cannot send an Authorization header, so the hub reads ?access_token=; only on the hub path and only when
//    no header is present (a query token anywhere else would end up in links, history and Referer headers).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            if (RealtimeAccessToken.TryReadFromQuery(context.HttpContext, HubPath, out string token))
                context.Token = token;
            return Task.CompletedTask;
        },
    };
});

// 2. SignalR and the sender. Returns ISignalRServerBuilder: with several instances, add a backplane here (for example
//    .AddStackExchangeRedis(...) with a channel prefix that names the environment).
builder.Services.AddRealtimeSignals();

// 3. The hub: authorization required, and the connection is closed when the token expires (the client reconnects with a new one).
app.MapRealtimeHub(HubPath);
```

## Keep the token out of logs

The query string carries the access token. Make sure nothing logs it:

- ASP.NET Core's `Microsoft.AspNetCore.Hosting.Diagnostics` logger writes the full URL at Information; set it to `Warning`.
- Request-logging middleware must skip the hub path (and not buffer its response).
- A reverse proxy's access and error logs: turn them off for the hub location.

## Reverse proxy

WebSockets need `Upgrade`/`Connection` headers and a read timeout above SignalR's 15 s keep-alive, for example in nginx:

```nginx
location ^~ /api/hubs/ {
    proxy_pass http://api:5000;
    proxy_http_version 1.1;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection "upgrade";
    proxy_read_timeout 120s;
    access_log off;
}
```

## Client

Connect with WebSockets and `skipNegotiation` (no sticky sessions needed), pass the token through `accessTokenFactory`, restart the
connection when the signed-in identity changes, and on a signal read again what changed.
