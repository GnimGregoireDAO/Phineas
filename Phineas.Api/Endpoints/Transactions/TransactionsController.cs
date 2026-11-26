using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Transactions.Contracts;
using Phineas.Application.Common.Models;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Transactions;

/// <summary>Creates and reads sales and financing transactions; financial data is never returned to Mechanic/Preparer.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
[Route("api/v1/transactions")]
[Produces("application/json")]
[Tags("Transactions")]
public sealed class TransactionsController : ControllerBase
{
    private readonly ITransactionService transactionService;

    /// <summary>Creates the transactions controller.</summary>
    public TransactionsController(ITransactionService transactionService)
    {
        this.transactionService = transactionService;
    }

    /// <summary>Lists transactions, newest first.</summary>
    [HttpGet]
    [EndpointName("ListTransactions")]
    [ProducesResponseType(typeof(PagedResult<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<TransactionResponse>>> List(
        [FromQuery] TransactionListQuery query,
        CancellationToken cancellationToken) =>
        Ok(await transactionService.SearchAsync(
            new TransactionSearchCriteria(query.Status, query.ClientId, query.VehicleId, new PageRequest(query.Page, query.PageSize)),
            cancellationToken));

    /// <summary>Gets a transaction.</summary>
    [HttpGet("{transactionId:guid}")]
    [EndpointName("GetTransaction")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> GetTransaction(
        Guid transactionId,
        CancellationToken cancellationToken) =>
        Ok(await transactionService.GetAsync(transactionId, cancellationToken));

    /// <summary>Creates a pending transaction for an Available or Reserved vehicle.</summary>
    [HttpPost]
    [EndpointName("CreateTransaction")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionResponse>> Create(
        CreateTransactionInputRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid local user identifier.");
        }

        var financing = request.Financing is null
            ? null
            : new FinancingDetails(
                request.Financing.DownPayment,
                request.Financing.TermMonths,
                request.Financing.InterestRate,
                request.Financing.Lender ?? string.Empty);

        var created = await transactionService.CreateAsync(
            new CreateTransactionRequest(
                request.ClientId ?? Guid.Empty,
                request.VehicleId ?? Guid.Empty,
                request.Kind ?? TransactionKind.Direct,
                request.Amount ?? 0,
                financing),
            actorUserId,
            cancellationToken);

        return CreatedAtAction(nameof(GetTransaction), new { transactionId = created.Id }, created);
    }

    /// <summary>Starts the Stripe card payment of an unpaid pending direct sale and returns the client secret.</summary>
    [HttpPost("{transactionId:guid}/payment-session")]
    [EndpointName("StartTransactionPayment")]
    [ProducesResponseType(typeof(PaymentSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PaymentSessionResponse>> StartPayment(
        Guid transactionId,
        CancellationToken cancellationToken) =>
        Ok(await transactionService.StartPaymentAsync(transactionId, cancellationToken));
}