using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Application.Transactions.Interfaces;

namespace Phineas.Api.Endpoints.Payments;

/// <summary>Receives Stripe events; authenticity is proven by the Stripe-Signature header, not by a user token.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/payments/stripe")]
[Tags("Payments")]
public sealed class StripeWebhookController : ControllerBase
{
    private readonly ITransactionService transactionService;

    /// <summary>Creates the Stripe webhook controller.</summary>
    public StripeWebhookController(ITransactionService transactionService)
    {
        this.transactionService = transactionService;
    }

    /// <summary>Verifies a Stripe event and records a succeeded card payment.</summary>
    [HttpPost("webhook")]
    [EndpointName("ReceiveStripeWebhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        await transactionService.HandlePaymentWebhookAsync(
            payload,
            Request.Headers["Stripe-Signature"].ToString(),
            cancellationToken);

        return Ok();
    }
}