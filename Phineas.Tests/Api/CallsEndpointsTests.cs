using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class CallsEndpointsTests(PhineasApiFactory factory) : IAsyncLifetime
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
    private Task<JsonElement> Get(Guid id, AppUser user, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Get, $"{Url}/{id}", user, expected);
    private Task<JsonElement> Current(AppUser user, HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Get, $"{Url}/current", user, expected);
    private Task<JsonElement> History(AppUser user, string query = "", HttpStatusCode expected = HttpStatusCode.OK) => Send(HttpMethod.Get, $"/api/v1/conversations/{conversationId}/calls{query}", user, expected);
    private async Task<int> Unread(AppUser user) => (await Send(HttpMethod.Get, $"{Url}/missed/unread-count", user, HttpStatusCode.OK)).GetProperty("count").GetInt32();
    private async Task<JsonElement> Connecting() { var call = await Start(); clock.Advance(TimeSpan.FromSeconds(5)); return await Accept(Id(call)); }
    private async Task<JsonElement> Active()
    {
        var call = await Connecting(); var id = Id(call); var generation = Generation(call);
        clock.Advance(TimeSpan.FromSeconds(3));
        await Action(id, "media-connected", caller, Media(callerEndpoint, generation));
        clock.Advance(TimeSpan.FromSeconds(2));
        return await Action(id, "media-connected", recipient, Media(recipientEndpoint, generation));
    }
    private async Task<Guid> Missed()
    {
        var id = Id(await Start()); clock.Advance(TimeSpan.FromSeconds(30));
        (await PhineasApiFactory.ExpireCallsAsync(server)).Should().Be(1);
        Status(await Get(id, recipient), "Missed"); return id;
    }

    [PostgresFact]
    public async Task IceServers_RequiresMatchingParticipantEndpointAndGeneration()
    {
        var call = await Connecting();
        var id = Id(call);
        var generation = Generation(call);
        var input = Media(callerEndpoint, generation);

        await Send(HttpMethod.Post, $"{Url}/{id}/ice-servers", null, HttpStatusCode.Unauthorized, input);
        await Action(id, "ice-servers", outsider, input, HttpStatusCode.NotFound);
        await Action(id, "ice-servers", caller, Media(Guid.NewGuid(), generation), HttpStatusCode.Conflict);
        await Action(id, "ice-servers", caller, Media(callerEndpoint, generation + 1), HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Current_Anonymous_Unauthorized()
    {
        await Send(HttpMethod.Get, $"{Url}/current", null, HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Initiate_Anonymous_Unauthorized()
    {
        await Send(HttpMethod.Post, Url, null, HttpStatusCode.Unauthorized, Invitation());
    }

    [PostgresFact]
    public async Task Current_NoRole_Forbidden()
    {
        var user = await factory.SeedUserAsync("no_role", "norole@test.local", null);
        await Current(user, HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Get_Outsider_NotFound()
    {
        await Get(Id(await Start()), outsider, HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task History_Outsider_NotFound()
    {
        await History(outsider, expected: HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Initiate_Outsider_NotFound()
    {
        await Send(HttpMethod.Post, Url, outsider, HttpStatusCode.NotFound, Invitation());
    }

    [PostgresFact]
    public async Task Initiate_Audio_Created()
    {
        var call = await Start();
        Status(call, "Ringing");
        call.GetProperty("type").GetString().Should().Be("Audio");
        call.GetProperty("callerId").GetGuid().Should().Be(caller.Id);
        call.GetProperty("recipientId").GetGuid().Should().Be(recipient.Id);
    }

    [PostgresFact]
    public async Task Initiate_Video_Created()
    {
        var call = await Start("Video");
        call.GetProperty("type").GetString().Should().Be("Video");
    }

    [PostgresFact]
    public async Task Initiate_EmptyEndpoint_BadRequest()
    {
        await Send(HttpMethod.Post, Url, caller, HttpStatusCode.BadRequest, Invitation(endpoint: Guid.Empty));
    }

    [PostgresFact]
    public async Task Initiate_UnknownConversation_NotFound()
    {
        await Send(HttpMethod.Post, Url, caller, HttpStatusCode.NotFound, Invitation(conversation: Guid.NewGuid()));
    }

    [PostgresFact]
    public async Task Initiate_Busy_Conflict()
    {
        await Start();
        await Send(HttpMethod.Post, Url, caller, HttpStatusCode.Conflict, Invitation());
    }

    [PostgresFact]
    public async Task Current_NoCall_NoContent()
    {
        await Current(caller, HttpStatusCode.NoContent);
    }

    [PostgresFact]
    public async Task Current_BothParticipants_SameCall()
    {
        var id = Id(await Start());
        Id(await Current(caller)).Should().Be(id);
        Id(await Current(recipient)).Should().Be(id);
    }

    [PostgresFact]
    public async Task Get_Participant_ReturnsCall()
    {
        var id = Id(await Start());
        Id(await Get(id, recipient)).Should().Be(id);
    }

    [PostgresFact]
    public async Task Get_Unknown_NotFound()
    {
        await Get(Guid.NewGuid(), caller, HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Accept_Recipient_Connecting()
    {
        Status(await Accept(Id(await Start())), "Connecting");
    }

    [PostgresFact]
    public async Task Accept_Caller_Forbidden()
    {
        await Action(Id(await Start()), "accept", caller, new { endpointId = callerEndpoint }, HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Accept_SecondEndpoint_Conflict()
    {
        var id = Id(await Start());
        await Accept(id);
        await Action(id, "accept", recipient, new { endpointId = Guid.NewGuid() }, HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Decline_Recipient_Declined()
    {
        Status(await Action(Id(await Start()), "decline", recipient), "Declined");
        await Current(caller, HttpStatusCode.NoContent);
    }

    [PostgresFact]
    public async Task Cancel_Caller_Cancelled()
    {
        Status(await Action(Id(await Start()), "cancel", caller, new { endpointId = callerEndpoint }), "Cancelled");
    }

    [PostgresFact]
    public async Task Accept_AtDeadline_Conflict()
    {
        var id = Id(await Start());
        clock.Advance(TimeSpan.FromSeconds(30));
        await Action(id, "accept", recipient, new { endpointId = recipientEndpoint }, HttpStatusCode.Conflict);
        Status(await Get(id, recipient), "Missed");
    }

    [PostgresFact]
    public async Task MediaConnected_OneParticipant_Connecting()
    {
        var c = await Connecting();
        Status(await Action(Id(c), "media-connected", caller, Media(callerEndpoint, Generation(c))), "Connecting");
    }

    [PostgresFact]
    public async Task MediaConnected_Both_Active()
    {
        Status(await Active(), "Active");
    }

    [PostgresFact]
    public async Task MediaConnected_ObsoleteGeneration_Conflict()
    {
        var c = await Connecting();
        await Action(Id(c), "media-connected", caller, Media(callerEndpoint, Generation(c) + 1), HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Reconnect_Active_Reconnecting()
    {
        var c = await Active();
        Status(await Action(Id(c), "reconnect", caller, Media(callerEndpoint, Generation(c))), "Reconnecting");
    }

    [PostgresFact]
    public async Task MediaFailed_Connecting_Failed()
    {
        var c = await Connecting();
        Status(await Action(Id(c), "media-failed", caller, Media(callerEndpoint, Generation(c))), "Failed");
    }

    [PostgresFact]
    public async Task Heartbeat_Active_UpdatesTimestamp()
    {
        var c = await Active();
        clock.Advance(TimeSpan.FromSeconds(10));
        Status(await Action(Id(c), "heartbeat", caller, Media(callerEndpoint, Generation(c))), "Active");
        await using var db = factory.CreateDbContext();
        var saved = await db.CallSessions.SingleAsync(x => x.Id == Id(c));
        saved.CallerLastHeartbeatAt.Should().Be(clock.GetUtcNow());
    }

    [PostgresFact]
    public async Task Heartbeat_WrongEndpoint_Conflict()
    {
        var c = await Active();
        await Action(Id(c), "heartbeat", caller, Media(Guid.NewGuid(), Generation(c)), HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Heartbeat_AtDeadline_Conflict()
    {
        var c = await Active();
        clock.Advance(TimeSpan.FromSeconds(60));
        await Action(Id(c), "heartbeat", caller, Media(callerEndpoint, Generation(c)), HttpStatusCode.Conflict);
        Status(await Get(Id(c), caller), "Failed");
    }

    [PostgresFact]
    public async Task End_Active_Completed()
    {
        var c = await Active();
        clock.Advance(TimeSpan.FromSeconds(20));
        var ended = await Action(Id(c), "end", caller, new { endpointId = callerEndpoint });
        Status(ended, "Completed");
        ended.GetProperty("durationSeconds").GetInt64().Should().Be(20);
    }

    [PostgresFact]
    public async Task End_Repeated_Idempotent()
    {
        var c = await Active();
        var first = await Action(Id(c), "end", caller, new { endpointId = callerEndpoint });
        clock.Advance(TimeSpan.FromSeconds(5));
        var second = await Action(Id(c), "end", caller, new { endpointId = callerEndpoint });
        second.GetProperty("endedAt").GetString().Should().Be(first.GetProperty("endedAt").GetString());
    }

    [PostgresFact]
    public async Task End_ReleasesBothParticipants()
    {
        var c = await Active();
        await Action(Id(c), "end", caller, new { endpointId = callerEndpoint });
        await Current(caller, HttpStatusCode.NoContent);
        await Current(recipient, HttpStatusCode.NoContent);
    }

    [PostgresFact]
    public async Task History_Empty()
    {
        (await History(caller)).GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [PostgresFact]
    public async Task History_ExcludesRinging()
    {
        await Start();
        (await History(caller)).GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [PostgresFact]
    public async Task History_IncludesTerminal()
    {
        var id = Id(await Start());
        await Action(id, "decline", recipient);
        var h = await History(caller);
        h.GetProperty("totalCount").GetInt32().Should().Be(1);
        Id(h.GetProperty("items")[0]).Should().Be(id);
    }

    [PostgresFact]
    public async Task History_Pagination()
    {
        var first = await Missed();
        clock.Advance(TimeSpan.FromSeconds(1));
        var second = await Missed();
        var h = await History(caller, "?page=1&pageSize=1");
        h.GetProperty("totalCount").GetInt32().Should().Be(2);
        Id(h.GetProperty("items")[0]).Should().Be(second);
        Id((await History(caller, "?page=2&pageSize=1")).GetProperty("items")[0]).Should().Be(first);
    }

    [PostgresFact]
    public async Task Missed_UnreadRecipientOnly()
    {
        await Missed();
        (await Unread(recipient)).Should().Be(1);
        (await Unread(caller)).Should().Be(0);
    }

    [PostgresFact]
    public async Task Read_Recipient_ClearsUnread()
    {
        var id = await Missed();
        await Action(id, "read", recipient);
        (await Unread(recipient)).Should().Be(0);
    }

    [PostgresFact]
    public async Task Read_Repeated_Idempotent()
    {
        var id = await Missed();
        var first = await Action(id, "read", recipient);
        clock.Advance(TimeSpan.FromSeconds(5));
        var second = await Action(id, "read", recipient);
        second.GetProperty("missedCallReadAt").GetString().Should().Be(first.GetProperty("missedCallReadAt").GetString());
    }

    [PostgresFact]
    public async Task Read_Caller_Forbidden()
    {
        await Action(await Missed(), "read", caller, expected: HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task RateLimit_SixthInvitation_TooManyRequests()
    {
        for (var i = 0;
        i < 5;
        i++)
        {
            var id = Id(await Start());
            await Action(id, "cancel", caller, new { endpointId = callerEndpoint });
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, Url).AsUser(caller.ClerkUserId, caller.Email).WithJson(Invitation());
        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromSeconds(60));
    }

    [PostgresFact]
    public async Task RateLimit_AfterWindow_AllowsInvitation()
    {
        for (var i = 0;
        i < 5;
        i++)
        {
            var id = Id(await Start());
            await Action(id, "cancel", caller, new { endpointId = callerEndpoint });
        }
        clock.Advance(TimeSpan.FromSeconds(60));
        Status(await Start(), "Ringing");
    }
}
