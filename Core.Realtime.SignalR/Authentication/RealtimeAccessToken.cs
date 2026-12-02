using Microsoft.AspNetCore.Http;

namespace NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Authentication;

/// <summary>
/// Reads the access token a browser's WebSocket sends in the query string (it cannot send an Authorization header). Only on the hub path
/// (matched by whole segments, so "/hubsx" is not "/hubs") and only when no Authorization header is present: a query token accepted
/// anywhere else would end up in download links, browser history and Referer headers. Call it from JwtBearer's OnMessageReceived.
/// </summary>
public static class RealtimeAccessToken
{
    public const string QueryParameter = "access_token";

    public static bool TryReadFromQuery(HttpContext context, PathString hubPath, out string token)
    {
        token = string.Empty;
        HttpRequest request = context.Request;
        if (!request.Path.StartsWithSegments(hubPath) || request.Headers.ContainsKey("Authorization"))
            return false;
        string? value = request.Query[QueryParameter];
        if (string.IsNullOrEmpty(value))
            return false;
        token = value;
        return true;
    }
}
