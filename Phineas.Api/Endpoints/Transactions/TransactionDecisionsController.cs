using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Transactions.Contracts;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Interfaces;

namespace Phineas.Api.Endpoints.Transactions;

/// <summary>Director decisions on pending transactions.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOnly)]
[Route("api/v1/transactions/{transactionId:guid}")]
[Produces("application/json")]
[Tags("Transactions")]
public sealed class TransactionDecisionsController : ControllerBase
{
    private readonly ITransactionDecisionService decisionService;

    /// <summary>Creates the transaction decisions controller.</summary>
    public TransactionDecisionsController(ITransactionDecisionService decisionService)
    {
        this.decisionService = decisionService;
    }

    /// <summary>Approves a pending transaction and marks its vehicle as sold.</summary>
    [HttpPost("approve")]
    [EndpointName("ApproveTransaction")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionResponse>> Approve(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        return Ok(await decisionService.ApproveAsync(transactionId, actorUserId, User.GetRoles(), cancellationToken));
    }

    /// <summary>Rejects a pending transaction with a mandatory reason.</summary>
    [HttpPost("reject")]
    [EndpointName("RejectTransaction")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionResponse>> Reject(
        Guid transactionId,
        RejectTransactionInputRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        return Ok(await decisionService.RejectAsync(
            transactionId,
            new RejectTransactionRequest(request.Reason ?? string.Empty),
            actorUserId,
            cancellationToken));
    }

    private ObjectResult InvalidToken() =>
        Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid authentication token",
            detail: "The token does not contain a valid local user identifier.");
}