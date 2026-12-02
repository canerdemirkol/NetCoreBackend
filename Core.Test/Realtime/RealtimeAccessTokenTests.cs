using Microsoft.AspNetCore.Http;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Authentication;
using Xunit;

namespace NetCoreBackend.NArchitecture.Core.Test.Realtime;

/// <summary>
/// A browser's WebSocket cannot send an Authorization header, so the hub takes the token from the query string. Only there: a query
/// token anywhere else would put tokens into links, history and Referer headers, and a header always wins.
/// </summary>
public class RealtimeAccessTokenTests
{
    private static readonly PathString HubPath = "/api/hubs/notifications";

    private static HttpContext Request(string path, string query, string? authorization = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        if (authorization is not null)
            context.Request.Headers.Authorization = authorization;
        return context;
    }

    [Theory]
    [InlineData("/api/hubs/notifications")]
    [InlineData("/api/hubs/notifications/negotiate")]
    public void OnTheHubPath_TheQueryTokenIsRead(string path)
    {
        Assert.True(RealtimeAccessToken.TryReadFromQuery(Request(path, "?access_token=abc.def"), HubPath, out string token));
        Assert.Equal("abc.def", token);
    }

    [Theory]
    [InlineData("/api/notifications/summary")]
    [InlineData("/api/hubs/notificationsx")]
    [InlineData("/files/api/hubs/notifications")]
    public void OnAnyOtherPath_TheQueryTokenIsIgnored(string path)
    {
        Assert.False(RealtimeAccessToken.TryReadFromQuery(Request(path, "?access_token=abc.def"), HubPath, out _));
    }

    [Fact]
    public void AnAuthorizationHeader_Wins_AndAMissingTokenIsNothing()
    {
        Assert.False(RealtimeAccessToken.TryReadFromQuery(Request("/api/hubs/notifications", "?access_token=abc", "Bearer xyz"), HubPath, out _));
        Assert.False(RealtimeAccessToken.TryReadFromQuery(Request("/api/hubs/notifications", ""), HubPath, out _));
    }
}
