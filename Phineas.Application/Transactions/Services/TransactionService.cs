using FluentValidation;
using Microsoft.Extensions.Logging;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common;
using Phineas.Application.Common.Models;
using Phineas.Application.Common.Validation;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Application.Transactions.Services;

public sealed class TransactionService(
    ITransactionRepository repository,
    IClientRepository clients,
    IVehicleRepository vehicles,
    IPaymentGateway payments,
    IValidator<CreateTransactionRequest> validator,
    ILogger<TransactionService> logger) : ITransactionService
{
    public async Task<TransactionResponse> CreateAsync(
        CreateTransactionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(request, cancellationToken);

        var client = await clients.GetByIdAsync(request.ClientId, cancellationToken)
            ?? throw new TransactionReferenceNotFoundException("client");
        var vehicle = await vehicles.GetByIdAsync(request.VehicleId, cancellationToken)
            ?? throw new TransactionReferenceNotFoundException("vehicle");

        if (!TransactionRules.CanSellVehicle(vehicle.Status))
        {
            throw new VehicleNotSellableException();
        }

        if (await repository.HasOpenTransactionForVehicleAsync(vehicle.Id, cancellationToken))
        {
            throw new VehicleAlreadyInTransactionException();
        }

        Transaction transaction = request.Kind == TransactionKind.Direct
            ? new DirectTransaction
            {
                PaymentMethod = PaymentMethods.StripeCard,
                PaidAt = DateTime.UtcNow
            }
            : new FinancingTransaction
            {
                DownPayment = request.Financing!.DownPayment,
                TermMonths = request.Financing.TermMonths,
                InterestRate = request.Financing.InterestRate,
                Lender = request.Financing.Lender.Trim()
            };

        transaction.ClientId = client.Id;
        transaction.VehicleId = vehicle.Id;
        transaction.CreatedByUserId = actorUserId;
        transaction.TotalAmount = request.Amount;
        transaction.Status = TransactionStatus.Pending;
        transaction.CreatedAt = DateTime.UtcNow;

        await repository.AddAsync(transaction, cancellationToken);

        return ToResponse(transaction, client.Name, VehicleLabel(vehicle));
    }

    public async Task<TransactionResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TransactionNotFoundException();

        return ToResponse(transaction);
    }

    public async Task<PagedResult<TransactionResponse>> SearchAsync(
        TransactionSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var result = await repository.SearchAsync(criteria, cancellationToken);

        return result.Map(ToResponse);
    }

    public async Task<PaymentSessionResponse> StartPaymentAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TransactionNotFoundException();

        if (transaction is not DirectTransaction direct
            || !TransactionRules.IsOpen(direct.Status)
            || direct.PaidAt is not null)
        {
            throw new PaymentNotAllowedException();
        }

        if (!payments.IsEnabled)
        {
            throw new PaymentProviderUnavailableException();
        }

        var intent = await payments.CreatePaymentIntentAsync(
            new PaymentIntentRequest(direct.Id, direct.TotalAmount),
            cancellationToken);

        if (direct.StripePaymentIntentId != intent.PaymentIntentId)
        {
            direct.StripePaymentIntentId = intent.PaymentIntentId;
            await repository.UpdateAsync(direct, cancellationToken);
        }

        return new PaymentSessionResponse(intent.ClientSecret, payments.PublishableKey, intent.AmountInCents, intent.Currency);
    }

    public async Task HandlePaymentWebhookAsync(
        string payload,
        string? signatureHeader,
        CancellationToken cancellationToken)
    {
        var paymentEvent = payments.ParseWebhook(payload, signatureHeader);

        if (paymentEvent is null || paymentEvent.Type != PaymentWebhookEventTypes.PaymentSucceeded)
        {
            return;
        }

        var transaction = await repository.GetByPaymentIntentIdAsync(paymentEvent.PaymentIntentId, cancellationToken);

        if (transaction is null)
        {
            logger.LogWarning("A payment succeeded for a payment intent that matches no transaction.");
            return;
        }

        if (transaction.PaidAt is not null)
        {
            return;
        }

        if (paymentEvent.AmountInCents != Money.ToCents(transaction.TotalAmount))
        {
            logger.LogWarning(
                "The amount received for transaction {TransactionId} does not match its total; it stays unpaid.",
                transaction.Id);
            return;
        }

        transaction.PaidAt = DateTime.UtcNow;
        await repository.UpdateAsync(transaction, cancellationToken);
    }

    private static string VehicleLabel(Vehicle vehicle) => $"{vehicle.Year} {vehicle.Make} {vehicle.Model}";

    private static DateTimeOffset ToUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTimeOffset? ToUtc(DateTime? value) => value is { } date ? ToUtc(date) : null;

    private static TransactionResponse ToResponse(Transaction transaction) =>
        ToResponse(
            transaction,
            transaction.Client?.Name ?? string.Empty,
            transaction.Vehicle is null ? string.Empty : VehicleLabel(transaction.Vehicle));

    private static TransactionResponse ToResponse(Transaction transaction, string clientName, string vehicleLabel) =>
        new(
            transaction.Id,
            transaction is FinancingTransaction ? TransactionKind.Financing : TransactionKind.Direct,
            transaction.Status,
            transaction.ClientId,
            clientName,
            transaction.VehicleId,
            vehicleLabel,
            transaction.TotalAmount,
            transaction.CreatedByUserId,
            ToUtc(transaction.CreatedAt),
            transaction.DecidedByUserId,
            ToUtc(transaction.DecisionAt),
            transaction.RejectionReason,
            transaction is DirectTransaction direct
                ? new DirectPaymentResponse(direct.PaymentMethod, direct.PaidAt is not null, ToUtc(direct.PaidAt))
                : null,
            transaction is FinancingTransaction financing
                ? new FinancingDetails(financing.DownPayment, financing.TermMonths, financing.InterestRate, financing.Lender ?? string.Empty)
                : null);
}