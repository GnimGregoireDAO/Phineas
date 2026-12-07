using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Phineas.Api.Authorization;
using Phineas.Application.Calling;
using Phineas.Application.Common.Models;

namespace Phineas.Api.Endpoints.Calling;

/// <summary>
/// Manages private audio and video calls.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/calls")]
[Produces("application/json")]
[Tags("Calling")]
[ProducesResponseType(
    typeof(ProblemDetails),
    StatusCodes.Status401Unauthorized)]
[ProducesResponseType(
    typeof(ProblemDetails),
    StatusCodes.Status403Forbidden)]
public sealed class CallsController : ControllerBase
{
    private readonly ICallService callService;

    /// <summary>
    /// Initializes the calls controller.
    /// </summary>
    /// <param name="callService">
    /// The application service responsible for managing calls.
    /// </param>
    public CallsController(ICallService callService)
    {
        this.callService = callService;
    }

    /// <summary>
    /// Initiates a private audio or video call.
    /// </summary>
    [HttpPost]
    [EndpointName("InitiateCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<CallResponse>> Initiate(
        InitiateCallInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var call = await callService.InitiateAsync(
            currentUserId,
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetCall),
            new { callId = call.Id },
            call);
    }

    /// <summary>
    /// Gets the authenticated user's current call.
    /// </summary>
    [HttpGet("current")]
    [EndpointName("GetCurrentCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status204NoContent)]
    public async Task<ActionResult<CallResponse>> GetCurrent(
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var call = await callService.GetCurrentCallAsync(
            currentUserId,
            cancellationToken);

        if (call is null)
        {
            return NoContent();
        }

        return Ok(call);
    }

    /// <summary>
    /// Gets a private call by its identifier.
    /// </summary>
    [HttpGet("{callId:guid}")]
    [EndpointName("GetCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CallResponse>> GetCall(
        Guid callId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.GetByIdAsync(
            currentUserId,
            callId,
            cancellationToken));
    }

    /// <summary>
    /// Issues temporary relay credentials to the authorized call endpoint.
    /// </summary>
    [HttpPost("{callId:guid}/ice-servers")]
    [EndpointName("GetCallIceServers")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(TurnCredentials), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnCredentials>> GetIceServers(
        Guid callId,
        MediaConnectionInput request,
        [FromServices] IOptions<TurnOptions> turnOptions,
        [FromServices] TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        await callService.AuthorizeSignalingAsync(
            currentUserId,
            callId,
            request.EndpointId,
            request.Generation,
            cancellationToken);

        var options = turnOptions.Value;

        if (options.Urls.Length == 0)
        {
            return NoContent();
        }

        return Ok(options.Issue(currentUserId, clock.GetUtcNow()));
    }

    /// <summary>
    /// Accepts an incoming call.
    /// </summary>
    [HttpPost("{callId:guid}/accept")]
    [EndpointName("AcceptCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> Accept(
        Guid callId,
        [FromBody] CallEndpointInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.AcceptAsync(
            currentUserId,
            callId,
            request.EndpointId,
            cancellationToken));
    }

    /// <summary>
    /// Declines an incoming call.
    /// </summary>
    [HttpPost("{callId:guid}/decline")]
    [EndpointName("DeclineCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> Decline(
        Guid callId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.DeclineAsync(
            currentUserId,
            callId,
            cancellationToken));
    }

    /// <summary>
    /// Cancels an outgoing call invitation.
    /// </summary>
    [HttpPost("{callId:guid}/cancel")]
    [EndpointName("CancelCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid callId,
        [FromBody] CallEndpointInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.CancelAsync(
            currentUserId,
            callId,
            request.EndpointId,
            cancellationToken));
    }

    /// <summary>
    /// Ends an established or connecting call.
    /// </summary>
    [HttpPost("{callId:guid}/end")]
    [EndpointName("EndCall")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> End(
        Guid callId,
        [FromBody] CallEndpointInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.EndAsync(
            currentUserId,
            callId,
            request.EndpointId,
            cancellationToken));
    }

    /// <summary>
    /// Confirms that a participant's media is connected.
    /// </summary>
    [HttpPost("{callId:guid}/media-connected")]
    [EndpointName("ConfirmCallMediaConnection")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> ConfirmMediaConnection(
        Guid callId,
        MediaConnectionInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.ConfirmMediaConnectionAsync(
            currentUserId,
            callId,
            request.EndpointId,
            request.Generation,
            cancellationToken));
    }

    /// <summary>
    /// Refreshes the presence of an authorized call endpoint.
    /// </summary>
    [HttpPost("{callId:guid}/heartbeat")]
    [EndpointName("RecordCallHeartbeat")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> RecordHeartbeat(
        Guid callId,
        [FromBody] MediaConnectionInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var call = await callService.RecordHeartbeatAsync(
            currentUserId,
            callId,
            request.EndpointId,
            request.Generation,
            cancellationToken);

        return Ok(call);
    }

    /// <summary>
    /// Starts the media reconnection process.
    /// </summary>
    [HttpPost("{callId:guid}/reconnect")]
    [EndpointName("StartCallReconnection")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> Reconnect(
        Guid callId,
        MediaConnectionInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.StartReconnectionAsync(
            currentUserId,
            callId,
            request.EndpointId,
            request.Generation,
            cancellationToken));
    }

    /// <summary>
    /// Reports an unrecoverable media connection failure.
    /// </summary>
    [HttpPost("{callId:guid}/media-failed")]
    [EndpointName("ReportCallMediaFailure")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> ReportMediaFailure(
        Guid callId,
        MediaConnectionInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.ReportMediaFailureAsync(
            currentUserId,
            callId,
            request.EndpointId,
            request.Generation,
            cancellationToken));
    }

    /// <summary>
    /// Gets the paginated call history of a private conversation.
    /// </summary>
    [HttpGet("/api/v1/conversations/{conversationId:guid}/calls")]
    [EndpointName("GetConversationCallHistory")]
    [ProducesResponseType(
        typeof(PagedResult<CallHistoryResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<CallHistoryResponse>>> GetHistory(
        Guid conversationId,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var (items, totalCount) =
            await callService.GetHistoryAsync(
                currentUserId,
                conversationId,
                page,
                pageSize,
                cancellationToken);

        return Ok(new PagedResult<CallHistoryResponse>(
            items,
            page,
            pageSize,
            totalCount));
    }

    /// <summary>
    /// Marks a missed call as read.
    /// </summary>
    [HttpPost("{callId:guid}/read")]
    [EndpointName("MarkMissedCallAsRead")]
    [ProducesResponseType(
        typeof(CallResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CallResponse>> MarkAsRead(
        Guid callId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await callService.MarkMissedCallAsReadAsync(
            currentUserId,
            callId,
            cancellationToken));
    }

    /// <summary>
    /// Counts unread missed calls for the authenticated user.
    /// </summary>
    [HttpGet("missed/unread-count")]
    [EndpointName("CountUnreadMissedCalls")]
    [ProducesResponseType(
        typeof(MissedCallCountResponse),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<MissedCallCountResponse>> CountUnread(
        CancellationToken cancellationToken)
    {
        if (!TryGetCallingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var count =
            await callService.CountUnreadMissedCallsAsync(
                currentUserId,
                cancellationToken);

        return Ok(new MissedCallCountResponse(count));
    }

    private bool TryGetCallingUserId(out Guid currentUserId)
    {
        currentUserId = Guid.Empty;

        return User.Identity?.IsAuthenticated == true
            && !string.IsNullOrWhiteSpace(
                User.FindFirst("sub")?.Value)
            && User.TryGetAppUserId(out currentUserId);
    }

    private ObjectResult InvalidAuthenticationToken() =>
        Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid authentication token",
            detail: "The token does not contain a valid local user identifier.");
}
