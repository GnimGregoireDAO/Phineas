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
public sealed class CallingHubAuthTests(PhineasApiFactory factory) : IAsyncLifetime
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

    private async Task Negotiate(AppUser? user, HttpStatusCode expected)
    {
        var result = await Send(HttpMethod.Post, "/hubs/calling/negotiate?negotiateVersion=1", user, expected, new { });
        if (expected == HttpStatusCode.OK)
            result.GetProperty("connectionToken").GetString().Should().NotBeNullOrWhiteSpace();
    }

    private static object Signal(Guid callId, Guid endpointId, int generation) => new { callId, endpointId, generation };
    private static object Description(
        Guid callId,
        Guid endpointId,
        int generation) =>
        new
        {
            callId,
            endpointId,
            generation,
            negotiationId = Guid.NewGuid(),
            sdp = "v=0\r\n"
        };
    private static object Ice(Guid callId, Guid endpointId, int generation) => new { callId, endpointId, generation, candidate = "candidate:1 1 UDP 2122260223 192.0.2.1 5000 typ host", sdpMid = "0", sdpMLineIndex = 0 };

    private async Task Invoke(AppUser user, string method, object payload, string? error = null)
    {
        await using var connection = Connection(user);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await connection.StartAsync(timeout.Token);
        if (error is null)
            await connection.InvokeAsync(method, payload, timeout.Token);
        else
        {
            Func<Task> attempt = () => connection.InvokeAsync(method, payload, timeout.Token);
            await attempt.Should().ThrowAsync<HubException>().WithMessage("*" + error + "*");
        }
    }

    [PostgresFact]
    public async Task Negotiate_Anonymous()
    {
        await Negotiate(null, HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Negotiate_Director()
    {
        await Negotiate(caller, HttpStatusCode.OK);
    }

    [PostgresFact]
    public async Task Negotiate_SalesAdvisor()
    {
        await Negotiate(recipient, HttpStatusCode.OK);
    }

    [PostgresFact]
    public async Task Negotiate_MechanicPreparer()
    {
        await Negotiate(outsider, HttpStatusCode.OK);
    }

    [PostgresFact]
    public async Task Negotiate_NoRole()
    {
        var user = await factory.SeedUserAsync("no_role", "norole@test.local", null);
        await Negotiate(user, HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Negotiate_Unknown()
    {
        var user = new AppUser { ClerkUserId = "unknown", Email = "unknown@test.local", DisplayName = "Unknown" };
        await Negotiate(user, HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Negotiate_Inactive()
    {
        await using var db = factory.CreateDbContext();
        var user = await db.AppUsers.SingleAsync(u => u.Id == outsider.Id);
        user.IsActive = false;
        await db.SaveChangesAsync();
        await Negotiate(outsider, HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Join_Caller()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), callerEndpoint, Generation(call)));
    }

    [PostgresFact]
    public async Task Join_Recipient()
    {
        var call = await Connecting();
        await Invoke(recipient, "JoinCall", Signal(Id(call), recipientEndpoint, Generation(call)));
    }

    [PostgresFact]
    public async Task Join_Outsider()
    {
        var call = await Connecting();
        await Invoke(outsider, "JoinCall", Signal(Id(call), callerEndpoint, Generation(call)), "Signaling is not authorized.");
    }

    [PostgresFact]
    public async Task Join_WrongEndpoint()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), Guid.NewGuid(), Generation(call)), "Signaling is not authorized.");
    }

    [PostgresFact]
    public async Task Join_OtherEndpoint()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), recipientEndpoint, Generation(call)), "Signaling is not authorized.");
    }

    [PostgresFact]
    public async Task Join_EmptyEndpoint()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), Guid.Empty, Generation(call)), "Invalid signaling request.");
    }

    [PostgresFact]
    public async Task Join_ZeroGeneration()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), callerEndpoint, 0), "Invalid signaling request.");
    }

    [PostgresFact]
    public async Task Join_WrongGeneration()
    {
        var call = await Connecting();
        await Invoke(caller, "JoinCall", Signal(Id(call), callerEndpoint, Generation(call) + 1), "Signaling is not authorized.");
    }

    [PostgresFact]
    public async Task Join_Ringing()
    {
        var call = await Start();
        await Invoke(caller, "JoinCall", Signal(Id(call), callerEndpoint, 1), "Signaling is not authorized.");
    }

    [PostgresFact]
    public async Task SendOffer_WithoutJoin()
    {
        var call = await Connecting();
        await Invoke(caller, "SendOffer", Description(Id(call), callerEndpoint, Generation(call)), "The endpoint must join the call first.");
    }

    [PostgresFact]
    public async Task SendAnswer_WithoutJoin()
    {
        var call = await Connecting();
        await Invoke(caller, "SendAnswer", Description(Id(call), callerEndpoint, Generation(call)), "The endpoint must join the call first.");
    }

    [PostgresFact]
    public async Task SendIceCandidate_WithoutJoin()
    {
        var call = await Connecting();
        await Invoke(caller, "SendIceCandidate", Ice(Id(call), callerEndpoint, Generation(call)), "The endpoint must join the call first.");
    }

    [PostgresFact]
    public async Task SendDescription_Outsider()
    {
        var call = await Connecting();
        var description = Description(Id(call), callerEndpoint, Generation(call));

        await Invoke(outsider, "SendOffer", description, "Signaling is not authorized.");
        await Invoke(outsider, "SendAnswer", description, "Signaling is not authorized.");
    }
}
