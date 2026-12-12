using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Phineas.Api.Authorization;
using Phineas.Api.Hubs.Calling;
using Phineas.Application.Calling;
using Phineas.Application.Messaging;

namespace Phineas.Api.Hubs;

/// <summary>
/// Provides private real-time calling and WebRTC signaling.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Any)]
public sealed class CallingHub : Hub
{
    private readonly ICallService callService;

    private const int MaxSdpLength = 24000;
    private const int MaxCandidateLength = 4096;
    private const int MaxIceMetadataLength = 256;

    private static readonly object JoinedGroupKey = new();

    /// <summary>
    /// Initializes the calling hub.
    /// </summary>
    public CallingHub(ICallService callService)
    {
        this.callService = callService;
    }

    /// <summary>
    /// Registers the connection in its authenticated user's group.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var user = Context.User;

        if (user is null ||
            user.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(
                user.FindFirst("sub")?.Value) ||
            !user.TryGetAppUserId(out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetUserGroup(userId),
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Registers the authorized endpoint for WebRTC signaling.
    /// </summary>

    public async Task JoinCall(CallSignalingInput input)
    {
        if (input is null)
        {
            throw new HubException("Invalid signaling request.");
        }

        var signaling = await AuthorizeAsync(
            input.CallId,
            input.EndpointId,
            input.Generation);

        var group = GetCurrentEndpointGroup(signaling);

        var alreadyJoined =
            Context.Items.TryGetValue(
                JoinedGroupKey,
                out var value) &&
            value is string joinedGroup &&
            joinedGroup == group;

        if (!alreadyJoined)
        {
            await RemoveJoinedGroupAsync();

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                group,
                Context.ConnectionAborted);

            Context.Items[JoinedGroupKey] = group;
        }

        var payload = new
        {
            CallId = signaling.CallId,
            SenderId = signaling.CurrentUserId,
            Generation = signaling.Generation
        };

        await Clients.Group(GetOtherEndpointGroup(signaling))
            .SendAsync(
                "CallEndpointReady",
                payload,
                Context.ConnectionAborted);
    }


    /// <summary>
    /// Relays an SDP offer to the authorized remote endpoint.
    /// </summary>
    public Task SendOffer(SessionDescriptionInput input)
    {
        return SendDescriptionAsync(
            input,
            "SdpOffer",
            "offer");
    }

    /// <summary>
    /// Relays an SDP answer to the authorized remote endpoint.
    /// </summary>
    public Task SendAnswer(SessionDescriptionInput input)
    {
        return SendDescriptionAsync(
            input,
            "SdpAnswer",
            "answer");
    }

    /// <summary>
    /// Relays an ICE candidate to the authorized remote endpoint.
    /// </summary>
    public async Task SendIceCandidate(IceCandidateInput input)
    {
        if (input is null ||
            string.IsNullOrWhiteSpace(input.Candidate) ||
            input.Candidate.Length > MaxCandidateLength ||
            input.SdpMid?.Length > MaxIceMetadataLength ||
            input.UsernameFragment?.Length > MaxIceMetadataLength ||
            input.SdpMLineIndex is < 0 or > 65535 ||
            (input.SdpMid is null &&
             input.SdpMLineIndex is null))
        {
            throw new HubException("Invalid ICE candidate.");
        }

        var signaling = await AuthorizeAsync(
            input.CallId,
            input.EndpointId,
            input.Generation);

        EnsureJoined(signaling);

        await Clients.Group(GetOtherEndpointGroup(signaling))
            .SendAsync(
                "IceCandidate",
                new
                {
                    CallId = signaling.CallId,
                    SenderId = signaling.CurrentUserId,
                    Generation = signaling.Generation,
                    Candidate = input.Candidate,
                    SdpMid = input.SdpMid,
                    SdpMLineIndex = input.SdpMLineIndex,
                    UsernameFragment = input.UsernameFragment
                },
                Context.ConnectionAborted);
    }

    /// <summary>
    /// Removes the connection from its private signaling group.
    /// </summary>
    public Task LeaveCall()
    {
        return RemoveJoinedGroupAsync();
    }

    private async Task SendDescriptionAsync(
        SessionDescriptionInput input,
        string eventName,
        string descriptionType)
    {
        if (input is null ||
            input.NegotiationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(input.Sdp) ||
            input.Sdp.Length > MaxSdpLength ||
            (input.ScreenStreamId is { } streamId &&
             (string.IsNullOrWhiteSpace(streamId) ||
              streamId.Length > MaxIceMetadataLength ||
              streamId.Any(char.IsWhiteSpace) ||
              streamId.Any(char.IsControl))))
        {
            throw new HubException(
                "Invalid session description.");
        }

        var signaling = await AuthorizeAsync(
            input.CallId,
            input.EndpointId,
            input.Generation);

        EnsureJoined(signaling);

        await Clients.Group(GetOtherEndpointGroup(signaling))
            .SendAsync(
                eventName,
                new
                {
                    CallId = signaling.CallId,
                    SenderId = signaling.CurrentUserId,
                    Generation = signaling.Generation,
                    NegotiationId = input.NegotiationId,
                    ScreenStreamId = input.ScreenStreamId,
                    Type = descriptionType,
                    Sdp = input.Sdp
                },
                Context.ConnectionAborted);
    }

    private async Task<CallSignalingContext> AuthorizeAsync(
        Guid callId,
        Guid endpointId,
        int generation)
    {
        if (callId == Guid.Empty ||
            endpointId == Guid.Empty ||
            generation <= 0)
        {
            throw new HubException("Invalid signaling request.");
        }

        var userId = GetCurrentUserId();

        try
        {
            return await callService.AuthorizeSignalingAsync(
                userId,
                callId,
                endpointId,
                generation,
                Context.ConnectionAborted);
        }
        catch (Exception exception) when (
            exception is CallAccessDeniedException or
            CallNotFoundException or
            ConversationNotFoundException or
            CallConflictException or
            CallExpiredException)
        {
            throw new HubException("Signaling is not authorized.");
        }
    }

    private Guid GetCurrentUserId()
    {
        var user = Context.User;

        if (user is null ||
            user.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(
                user.FindFirst("sub")?.Value) ||
            !user.TryGetAppUserId(out var userId))
        {
            throw new HubException("Invalid authentication.");
        }

        return userId;
    }

    private void EnsureJoined(CallSignalingContext signaling)
    {
        if (!Context.Items.TryGetValue(
                JoinedGroupKey,
                out var value) ||
            value is not string group ||
            group != GetCurrentEndpointGroup(signaling))
        {
            throw new HubException(
                "The endpoint must join the call first.");
        }
    }

    private async Task RemoveJoinedGroupAsync()
    {
        if (Context.Items.TryGetValue(
                JoinedGroupKey,
                out var value) &&
            value is string group)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                group,
                Context.ConnectionAborted);

            Context.Items.Remove(JoinedGroupKey);
        }
    }

    internal static string GetUserGroup(Guid userId) =>
        $"calling:user:{userId:D}";

    private static string GetCurrentEndpointGroup(
        CallSignalingContext signaling)
    {
        return GetEndpointGroup(
            signaling.CallId,
            signaling.CurrentUserId,
            signaling.CurrentEndpointHash,
            signaling.Generation);
    }

    private static string GetOtherEndpointGroup(
        CallSignalingContext signaling)
    {
        return GetEndpointGroup(
            signaling.CallId,
            signaling.OtherUserId,
            signaling.OtherEndpointHash,
            signaling.Generation);
    }

    private static string GetEndpointGroup(
        Guid callId,
        Guid userId,
        string endpointHash,
        int generation)
    {
        return $"calling:call:{callId:D}" +
               $":user:{userId:D}" +
               $":endpoint:{endpointHash}" +
               $":generation:{generation}";
    }
}
