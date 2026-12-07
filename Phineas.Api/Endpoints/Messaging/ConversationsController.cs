using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Phineas.Api.Authorization;
using Phineas.Application.Common.Models;
using Phineas.Application.Messaging;

namespace Phineas.Api.Endpoints.Messaging;

/// <summary>
/// Manages private conversations and messages.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/conversations")]
[Produces("application/json")]
[Tags("Messaging")]
[ProducesResponseType(
    typeof(ProblemDetails),
    StatusCodes.Status401Unauthorized)]
[ProducesResponseType(
    typeof(ProblemDetails),
    StatusCodes.Status403Forbidden)]
public sealed class ConversationsController : ControllerBase
{
    /// <summary>
    /// Rate limiting policy for sending messages.
    /// </summary>
    public const string RateLimitPolicy = "messaging";

    private readonly IConversationService conversationService;

    /// <summary>
    /// Creates the conversations controller.
    /// </summary>
    public ConversationsController(
        IConversationService conversationService)
    {
        this.conversationService = conversationService;
    }

    /// <summary>
    /// Creates or retrieves a direct conversation.
    /// </summary>
    [HttpPost]
    [EndpointName("CreateConversation")]
    [ProducesResponseType(
        typeof(ConversationResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationResponse>> Create(
        CreateConversationInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var conversation = await conversationService.CreateAsync(
            currentUserId,
            request,
            cancellationToken);

        return Ok(conversation);
    }

    /// <summary>
    /// Lists the authenticated user's conversations.
    /// </summary>
    [HttpGet]
    [EndpointName("ListConversations")]
    [ProducesResponseType(
        typeof(PagedResult<ConversationResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ConversationResponse>>> List(
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var (items, totalCount) =
            await conversationService.ListAsync(
                currentUserId,
                page,
                pageSize,
                cancellationToken);

        return Ok(new PagedResult<ConversationResponse>(
            items,
            page,
            pageSize,
            totalCount));
    }

    /// <summary>
    /// Gets a private conversation.
    /// </summary>
    [HttpGet("{conversationId:guid}")]
    [EndpointName("GetConversation")]
    [ProducesResponseType(
        typeof(ConversationResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationResponse>> GetConversation(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        return Ok(await conversationService.GetByIdAsync(
            currentUserId,
            conversationId,
            cancellationToken));
    }

    /// <summary>
    /// Gets paginated messages from a private conversation.
    /// </summary>
    [HttpGet("{conversationId:guid}/messages")]
    [EndpointName("GetConversationMessages")]
    [ProducesResponseType(
        typeof(PagedResult<MessageResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<MessageResponse>>> GetMessages(
        Guid conversationId,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var (items, totalCount) =
            await conversationService.GetMessagesAsync(
                currentUserId,
                conversationId,
                page,
                pageSize,
                cancellationToken);

        return Ok(new PagedResult<MessageResponse>(
            items,
            page,
            pageSize,
            totalCount));
    }

    /// <summary>
    /// Persists a message and notifies its recipient.
    /// </summary>
    [HttpPost("{conversationId:guid}/messages")]
    [EnableRateLimiting(RateLimitPolicy)]
    [EndpointName("SendConversationMessage")]
    [ProducesResponseType(
        typeof(MessageResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<MessageResponse>> SendMessage(
        Guid conversationId,
        SendMessageInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var message = await conversationService.SendMessageAsync(
            currentUserId,
            conversationId,
            request,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            message);
    }

    /// <summary>
    /// Updates the authenticated user's read position.
    /// </summary>
    [HttpPut("{conversationId:guid}/read")]
    [EndpointName("MarkConversationAsRead")]
    [ProducesResponseType(
        typeof(MarkAsReadResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarkAsReadResponse>> MarkAsRead(
        Guid conversationId,
        MarkAsReadInput request,
        CancellationToken cancellationToken)
    {
        if (!TryGetMessagingUserId(out var currentUserId))
        {
            return InvalidAuthenticationToken();
        }

        var lastReadSequence =
            await conversationService.MarkAsReadAsync(
                currentUserId,
                conversationId,
                request,
                cancellationToken);

        return Ok(new MarkAsReadResponse(
            conversationId,
            lastReadSequence));
    }

    private bool TryGetMessagingUserId(out Guid currentUserId)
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