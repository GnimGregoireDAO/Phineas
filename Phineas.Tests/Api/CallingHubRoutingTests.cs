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
public sealed class CallingHubRoutingTests(PhineasApiFactory factory) : IAsyncLifetime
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
    private const string Sdp = "v=0\r\n";
    private const string Candidate = "candidate:1 1 UDP 2122260223 192.0.2.1 5000 typ host";
    private static readonly Guid NegotiationId =
        Guid.NewGuid();

    private static object Payload(
        string method,
        Guid callId,
        Guid endpointId,
        int generation) =>
        method == "SendIceCandidate"
            ? new
            {
                callId,
                endpointId,
                generation,
                candidate = Candidate,
                sdpMid = "0",
                sdpMLineIndex = 0,
                usernameFragment = "test"
            }
            : new
            {
                callId,
                endpointId,
                generation,
                negotiationId = NegotiationId,
                sdp = Sdp,
                screenStreamId = "screen-stream"
            };

    private static TaskCompletionSource<JsonElement> Receive(HubConnection connection, string name)
    {
        var result = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<JsonElement>(name, payload => { result.TrySetResult(payload.Clone()); });
        return result;
    }

    private static async Task NoEvent(params Task[] events)
    {
        var delay = Task.Delay(TimeSpan.FromSeconds(1));
        (await Task.WhenAny(events.Append(delay))).Should().BeSameAs(delay);
    }

    private static void Verify(
        JsonElement payload,
        Guid id,
        Guid sender,
        int generation,
        string eventName)
    {
        payload.GetProperty("callId")
            .GetGuid().Should().Be(id);

        payload.GetProperty("senderId")
            .GetGuid().Should().Be(sender);

        payload.GetProperty("generation")
            .GetInt32().Should().Be(generation);

        if (eventName == "IceCandidate")
        {
            payload.GetProperty("candidate")
                .GetString().Should().Be(Candidate);

            payload.GetProperty("sdpMid")
                .GetString().Should().Be("0");

            payload.GetProperty("sdpMLineIndex")
                .GetInt32().Should().Be(0);

            payload.GetProperty("usernameFragment")
                .GetString().Should().Be("test");
        }
        else if (eventName != "CallEndpointReady")
        {
            payload.GetProperty("negotiationId")
                .GetGuid().Should().Be(NegotiationId);

            payload.GetProperty("sdp")
                .GetString().Should().Be(Sdp);

            payload.GetProperty("screenStreamId")
                .GetString().Should().Be("screen-stream");

            payload.GetProperty("type")
                .GetString().Should().Be(
                    eventName == "SdpOffer"
                        ? "offer"
                        : "answer");
        }
    }

    private async Task Route(string method, string eventName, bool reverse = false, bool joinSender = true, bool joinReceiver = true, bool leaveReceiver = false, bool leaveSender = false, bool reconnect = false, bool rejoinReceiver = true)
    {
        var call = await Connecting();
        var id = Id(call); var generation = Generation(call);
        var sender = reverse ? recipient : caller;
        var receiver = reverse ? caller : recipient;
        var senderEndpoint = reverse ? recipientEndpoint : callerEndpoint;
        var receiverEndpoint = reverse ? callerEndpoint : recipientEndpoint;
        await using var from = Connection(sender);
        await using var to = Connection(receiver);
        await using var other = Connection(outsider);
        await using var tab = Connection(receiver);
        await using var senderTab = Connection(sender);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await Task.WhenAll(from.StartAsync(ct), to.StartAsync(ct), other.StartAsync(ct), tab.StartAsync(ct), senderTab.StartAsync(ct));
        if (joinReceiver) await to.InvokeAsync("JoinCall", Signal(id, receiverEndpoint, generation), ct);
        if (joinSender && method != "JoinCall") await from.InvokeAsync("JoinCall", Signal(id, senderEndpoint, generation), ct);
        if (leaveReceiver) await to.InvokeAsync("LeaveCall", ct);
        if (leaveSender) await from.InvokeAsync("LeaveCall", ct);
        if (reconnect)
        {
            await Action(id, "media-connected", caller, Media(callerEndpoint, generation));
            await Action(id, "media-connected", recipient, Media(recipientEndpoint, generation));
            var updated = await Action(id, "reconnect", caller, Media(callerEndpoint, generation));
            var oldGeneration = generation;
            generation = Generation(updated);
            generation.Should().BeGreaterThan(oldGeneration);
            Func<Task> stale = () => from.InvokeAsync("SendOffer", Payload("SendOffer", id, senderEndpoint, oldGeneration), ct);
            await stale.Should().ThrowAsync<HubException>().WithMessage("*Signaling is not authorized.*");
            await from.InvokeAsync("JoinCall", Signal(id, senderEndpoint, generation), ct);
            if (rejoinReceiver) await to.InvokeAsync("JoinCall", Signal(id, receiverEndpoint, generation), ct);
        }
        var received = Receive(to, eventName);
        var external = Receive(other, eventName);
        var extraTab = Receive(tab, eventName);
        var self = Receive(from, eventName);
        var ownTab = Receive(senderTab, eventName);
        if (leaveSender)
        {
            Func<Task> attempt = () => from.InvokeAsync(method, Payload(method, id, senderEndpoint, generation), ct);
            await attempt.Should().ThrowAsync<HubException>().WithMessage("*The endpoint must join the call first.*");
        }
        else
        {
            await from.InvokeAsync(method, method == "JoinCall" ? Signal(id, senderEndpoint, generation) : Payload(method, id, senderEndpoint, generation), ct);
        }
        if (joinReceiver && !leaveReceiver && !leaveSender && (!reconnect || rejoinReceiver))
        {
            Verify(await received.Task.WaitAsync(TimeSpan.FromSeconds(10)), id, sender.Id, generation, eventName);
            await NoEvent(external.Task, extraTab.Task, self.Task, ownTab.Task);
        }
        else await NoEvent(received.Task, external.Task, extraTab.Task, self.Task, ownTab.Task);
    }

    [PostgresFact]
    public Task Ready_CallerToRecipient() => Route("JoinCall", "CallEndpointReady");

    [PostgresFact]
    public Task Ready_RecipientToCaller() => Route("JoinCall", "CallEndpointReady", reverse: true);

    [PostgresFact]
    public Task Offer_CallerToRecipient() => Route("SendOffer", "SdpOffer");

    [PostgresFact]
    public Task Offer_RecipientToCaller() => Route("SendOffer", "SdpOffer", reverse: true);

    [PostgresFact]
    public Task Offer_ReceiverNotJoined() => Route("SendOffer", "SdpOffer", joinReceiver: false);

    [PostgresFact]
    public Task Answer_RecipientToCaller() => Route("SendAnswer", "SdpAnswer", reverse: true);

    [PostgresFact]
    public Task Answer_CallerToRecipient() => Route("SendAnswer", "SdpAnswer");

    [PostgresFact]
    public Task Ice_CallerToRecipient() => Route("SendIceCandidate", "IceCandidate");

    [PostgresFact]
    public Task Ice_RecipientToCaller() => Route("SendIceCandidate", "IceCandidate", reverse: true);

    [PostgresFact]
    public Task Ice_ReceiverNotJoined() => Route("SendIceCandidate", "IceCandidate", joinReceiver: false);

    [PostgresFact]
    public Task Answer_UnjoinedTabsExcluded() => Route("SendAnswer", "SdpAnswer", joinReceiver: false);

    [PostgresFact]
    public Task Ready_UnjoinedTabsExcluded() => Route("JoinCall", "CallEndpointReady", joinReceiver: false);

    [PostgresFact]
    public Task Leave_ReceiverStopsReceiving() => Route("SendOffer", "SdpOffer", leaveReceiver: true);

    [PostgresFact]
    public Task Leave_SenderCannotSend() => Route("SendOffer", "SdpOffer", leaveSender: true);

    [PostgresFact]
    public Task Reconnect_OldGroupExcluded() => Route("SendOffer", "SdpOffer", reconnect: true, rejoinReceiver: false);

    [PostgresFact]
    public Task Reconnect_NewGroupReceives() => Route("SendOffer", "SdpOffer", reconnect: true);

    [PostgresFact]
    public Task Offer_EmptyNegotiationIdRejected() =>
        RejectEmptyNegotiationId("SendOffer", "SdpOffer");

    [PostgresFact]
    public Task Answer_EmptyNegotiationIdRejected() =>
        RejectEmptyNegotiationId("SendAnswer", "SdpAnswer");

    private async Task RejectEmptyNegotiationId(
        string method,
        string eventName)
    {
        var call = await Connecting();

        var id = Id(call);
        var generation = Generation(call);

        await using var from = Connection(caller);
        await using var to = Connection(recipient);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var ct = timeout.Token;

        await Task.WhenAll(
            from.StartAsync(ct),
            to.StartAsync(ct));

        await from.InvokeAsync(
            "JoinCall",
            Signal(id, callerEndpoint, generation),
            ct);

        await to.InvokeAsync(
            "JoinCall",
            Signal(id, recipientEndpoint, generation),
            ct);

        var received = Receive(to, eventName);

        Func<Task> attempt = () => from.InvokeAsync(
            method,
            new
            {
                callId = id,
                endpointId = callerEndpoint,
                generation,
                negotiationId = Guid.Empty,
                sdp = Sdp
            },
            ct);

        await attempt.Should()
            .ThrowAsync<HubException>()
            .WithMessage("*Invalid session description.*");

        await NoEvent(received.Task);
    }
}
