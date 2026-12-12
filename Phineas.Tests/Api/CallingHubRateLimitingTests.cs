using System.Net;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class CallingHubRateLimitingTests(PhineasApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/v1/calls";
    private readonly ManualTimeProvider clock = new(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()).AddDays(1));
    private WebApplicationFactory<Program> server = null!;
    private HttpClient client = null!;
    private AppUser caller = null!, recipient = null!, outsider = null!;
    private Guid conversationId;
    private readonly Guid callerEndpoint = Guid.NewGuid();
    private readonly Guid recipientEndpoint = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        if (!factory.IsAvailable) return;
        await factory.ResetDataAsync();
        server = factory.CreateCallingTestFactory(clock);
        client = server.CreateClient();
        caller = await factory.SeedUserAsync("call_caller", "caller@test.local", UserRoleNames.Director);
        recipient = await factory.SeedUserAsync("call_recipient", "recipient@test.local", UserRoleNames.SalesAdvisor);
        outsider = await factory.SeedUserAsync("call_outsider", "outsider@test.local", UserRoleNames.MechanicPreparer);
        var conversation = await Send(HttpMethod.Post, "/api/v1/conversations", caller, HttpStatusCode.OK, new { recipientId = recipient.Id });
        conversationId = conversation.GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (server is not null) await server.DisposeAsync();
    }

    private async Task<JsonElement> Send(HttpMethod method, string url, AppUser? user, HttpStatusCode expected, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (user is not null) request.AsUser(user.ClerkUserId, user.Email);
        if (body is not null) request.WithJson(body);
        using var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(expected, "response: {0}", content);
        if (string.IsNullOrWhiteSpace(content)) return default;
        using var document = JsonDocument.Parse(content);
        return document.RootElement.Clone();
    }

    private object Invitation(string type = "Audio", Guid? conversation = null, Guid? endpoint = null) =>
        new { conversationId = conversation ?? conversationId, type, endpointId = endpoint ?? callerEndpoint };
    private Task<JsonElement> Start(string type = "Audio") => Send(HttpMethod.Post, Url, caller, HttpStatusCode.Created, Invitation(type));
    private static Guid Id(JsonElement call) => call.GetProperty("id").GetGuid();
    private static int Generation(JsonElement call) => call.GetProperty("mediaConnectionGeneration").GetInt32();
    private static void Status(JsonElement call, string status) => call.GetProperty("status").GetString().Should().Be(status);
    private Task<JsonElement> Action(Guid id, string action, AppUser user, object? body = null, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Post, $"{Url}/{id}/{action}", user, expected, body);
    private Task<JsonElement> Accept(Guid id) => Action(id, "accept", recipient, new { endpointId = recipientEndpoint });
    private object Media(Guid endpointId, int generation) => new { endpointId, generation };
    private async Task<JsonElement> Connecting() => await Accept(Id(await Start()));

    private HubConnection Connection(AppUser user) => new HubConnectionBuilder()
        .WithUrl(new Uri(client.BaseAddress!, "/hubs/calling"), options =>
        {
            options.Transports = HttpTransportType.LongPolling;
            options.HttpMessageHandlerFactory = _ => server.Server.CreateHandler();
            options.Headers[TestAuthHandler.SubjectHeader] = user.ClerkUserId;
            options.Headers[TestAuthHandler.EmailHeader] = user.Email;
            options.Headers[TestAuthHandler.NameHeader] = user.DisplayName;
        }).Build();

    private static object Signal(Guid callId, Guid endpointId, int generation) => new { callId, endpointId, generation };
    private const string RateError = "calling.signaling.rate_limited";

    private async Task<HubConnection> Open(AppUser user)
    {
        var connection = Connection(user);
        try { await connection.StartAsync().WaitAsync(TimeSpan.FromSeconds(20)); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    private static Task Join(HubConnection connection, object signal) =>
        connection.InvokeAsync("JoinCall", signal).WaitAsync(TimeSpan.FromSeconds(10));

    private static async Task Fill(HubConnection connection, object signal, int count = 120)
    {
        for (var i = 0; i < count; i++) await Join(connection, signal);
    }

    private static async Task Reject(HubConnection connection, object signal)
    {
        Func<Task> attempt = () => Join(connection, signal);
        await attempt.Should().ThrowAsync<HubException>().WithMessage("*" + RateError + "*");
    }

    private async Task<object> Prepare()
    {
        var call = await Connecting();
        return Signal(Id(call), callerEndpoint, Generation(call));
    }

    [PostgresFact]
    public async Task BelowLimit_Allowed()
    {
        var signal = await Prepare();
        await using var connection = await Open(caller);
        await Fill(connection, signal, 10);
    }

    [PostgresFact]
    public async Task ExactLimit_Allowed()
    {
        var signal = await Prepare();
        await using var connection = await Open(caller);
        await Fill(connection, signal);
    }

    [PostgresFact]
    public async Task AboveLimit_Rejected()
    {
        var signal = await Prepare();
        await using var connection = await Open(caller);
        await Fill(connection, signal);
        await Reject(connection, signal);
    }

    [PostgresFact]
    public async Task DifferentUsers_Independent()
    {
        var call = await Connecting();
        await using var first = await Open(caller);
        await using var second = await Open(recipient);
        var signal = Signal(Id(call), callerEndpoint, Generation(call));
        await Fill(first, signal);
        await Reject(first, signal);
        await Join(second, Signal(Id(call), recipientEndpoint, Generation(call)));
    }

    [PostgresFact]
    public async Task SameUser_TabsShareLimit()
    {
        var signal = await Prepare();
        await using var first = await Open(caller);
        await using var second = await Open(caller);
        await Task.WhenAll(Fill(first, signal, 60), Fill(second, signal, 60));
        await Reject(second, signal);
    }

    [PostgresFact]
    public async Task LeaveCall_Exempt()
    {
        var signal = await Prepare();
        await using var connection = await Open(caller);
        await Fill(connection, signal);
        await Reject(connection, signal);
        await connection.InvokeAsync("LeaveCall").WaitAsync(TimeSpan.FromSeconds(10));
    }

    [PostgresFact]
    public async Task WindowRenewal_AllowsNewInvocation()
    {
        var signal = await Prepare();
        await using var connection = await Open(caller);
        await Fill(connection, signal);
        await Reject(connection, signal);
        await Task.Delay(TimeSpan.FromSeconds(11));
        await Join(connection, signal);
    }

    [PostgresFact]
    public async Task ConcurrentConnections_RespectLimit()
    {
        var signal = await Prepare();
        await using var first = await Open(caller);
        await using var second = await Open(caller);
        async Task<int> Burst(HubConnection connection)
        {
            var accepted = 0;
            for (var i = 0; i < 70; i++)
            {
                try { await Join(connection, signal); accepted++; }
                catch (HubException ex) when (ex.Message.Contains(RateError)) { }
            }
            return accepted;
        }
        var results = await Task.WhenAll(Burst(first), Burst(second));
        results.Sum().Should().Be(120);
    }

    [PostgresFact]
    public async Task Reconnect_PreservesCounter()
    {
        var signal = await Prepare();
        await using var first = await Open(caller);
        await Fill(first, signal);
        await first.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await using var second = await Open(caller);
        await Reject(second, signal);
    }

    [PostgresFact]
    public async Task ActiveCall_RemainsActiveAfterLimit()
    {
        var call = await Connecting();
        var id = Id(call);
        var generation = Generation(call);
        await Action(id, "media-connected", caller, Media(callerEndpoint, generation));
        await Action(id, "media-connected", recipient, Media(recipientEndpoint, generation));
        var signal = Signal(id, callerEndpoint, generation);
        await using var connection = await Open(caller);
        await Fill(connection, signal);
        await Reject(connection, signal);
        var current = await Send(HttpMethod.Get, $"{Url}/{id}", caller, HttpStatusCode.OK);
        Status(current, "Active");
    }
}
