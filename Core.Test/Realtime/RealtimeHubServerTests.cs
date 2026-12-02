using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetCoreBackend.NArchitecture.Core.Realtime.Abstractions;
using NetCoreBackend.NArchitecture.Core.Realtime.SignalR.Extensions;
using Xunit;

namespace NetCoreBackend.NArchitecture.Core.Test.Realtime;

/// <summary>
/// The hub end to end on a test server: nobody connects without signing in, and a signal reaches only the users it names, on each of
/// their connections.
/// </summary>
public class RealtimeHubServerTests : IAsyncLifetime
{
    private const string HubPath = "/hubs/realtime";
    private const string Signal = "somethingChanged";
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private IHost _host = default!;

    // Signs the caller in as the user named by the bearer value; no header, no user.
    private sealed class BearerIsTheUser(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string header = Request.Headers.Authorization.ToString();
            if (!header.StartsWith("Bearer ", StringComparison.Ordinal))
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, header["Bearer ".Length..])], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    public async Task InitializeAsync()
    {
        _host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, BearerIsTheUser>("Test", _ => { });
                    services.AddAuthorization();
                    services.AddRealtimeSignals();
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseAuthorization();
                    app.UseEndpoints(endpoints => endpoints.MapRealtimeHub(HubPath));
                }))
            .StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    private HubConnection Connect(string userId) => new HubConnectionBuilder()
        .WithUrl($"http://localhost{HubPath}", o =>
        {
            o.Transports = HttpTransportType.LongPolling;
            o.HttpMessageHandlerFactory = _ => _host.GetTestServer().CreateHandler();
            o.AccessTokenProvider = () => Task.FromResult<string?>(userId);
        })
        .Build();

    [Fact]
    public async Task WithoutSigningIn_TheHubAnswers401()
    {
        HttpResponseMessage negotiate = await _host.GetTestClient().PostAsync($"{HubPath}/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.Unauthorized, negotiate.StatusCode);
    }

    [Fact]
    public async Task ASignal_ReachesEveryConnectionOfTheNamedUser_AndNoOneElse()
    {
        await using HubConnection first = Connect("u1"), second = Connect("u1"), other = Connect("u2");
        var firstGot = new TaskCompletionSource();
        var secondGot = new TaskCompletionSource();
        var otherGot = new TaskCompletionSource();
        first.On(Signal, () => firstGot.TrySetResult());
        second.On(Signal, () => secondGot.TrySetResult());
        other.On(Signal, () => otherGot.TrySetResult());
        await Task.WhenAll(first.StartAsync(), second.StartAsync(), other.StartAsync());

        await _host.Services.GetRequiredService<IRealtimeUserNotifier>().SignalUsersAsync(["u1"], Signal, CancellationToken.None);
        await Task.WhenAll(firstGot.Task, secondGot.Task).WaitAsync(Wait);

        Assert.False(otherGot.Task.IsCompleted);
    }
}
