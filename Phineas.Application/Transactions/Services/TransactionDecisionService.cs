using FluentValidation;
using Phineas.Application.Common.Validation;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Application.Transactions.Services;

public sealed class TransactionDecisionService(
    ITransactionRepository repository,
    ITransactionService transactions,
    IVehicleStatusService vehicleStatus,
    IPaymentGateway payments,
    IValidator<RejectTransactionRequest> validator) : ITransactionDecisionService
{
    public const string SaleApprovedNote = "Sale approved by the director";

    public async Task<TransactionResponse> ApproveAsync(
        Guid id,
        Guid actorUserId,
        IReadOnlyCollection<string> actorRoles,
        CancellationToken cancellationToken)
    {
        var transaction = await LoadPendingAsync(id, cancellationToken);

        if (payments.IsEnabled && transaction is DirectTransaction { PaidAt: null })
        {
            throw new TransactionPaymentRequiredException();
        }

        var currentVehicleStatus = transaction.Vehicle?.Status
            ?? throw new TransactionReferenceNotFoundException("vehicle");

        if (!TransactionDecisionRules.CanCompleteSale(currentVehicleStatus))
        {
            throw new VehicleNotSellableException();
        }

        await DecideAsync(transaction, TransactionStatus.Approved, actorUserId, null, cancellationToken);

        if (currentVehicleStatus == VehicleStatus.Available)
        {
            await vehicleStatus.ChangeStatusAsync(
                transaction.VehicleId,
                new ChangeVehicleStatusRequest(VehicleStatus.Reserved, SaleApprovedNote),
                actorUserId,
                actorRoles,
                cancellationToken);
        }

        if (currentVehicleStatus != VehicleStatus.Sold)
        {
            await vehicleStatus.ChangeStatusAsync(
                transaction.VehicleId,
                new ChangeVehicleStatusRequest(VehicleStatus.Sold, SaleApprovedNote),
                actorUserId,
                actorRoles,
                cancellationToken);
        }

        return await transactions.GetAsync(id, cancellationToken);
    }

    public async Task<TransactionResponse> RejectAsync(
        Guid id,
        RejectTransactionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(request, cancellationToken);

        var transaction = await LoadPendingAsync(id, cancellationToken);

        await DecideAsync(transaction, TransactionStatus.Rejected, actorUserId, request.Reason.Trim(), cancellationToken);

        return await transactions.GetAsync(id, cancellationToken);
    }

    private async Task<Transaction> LoadPendingAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new TransactionNotFoundException();

        if (!TransactionDecisionRules.CanDecide(transaction.Status))
        {
            throw new TransactionNotPendingException();
        }

        return transaction;
    }

    private async Task DecideAsync(
        Transaction transaction,
        TransactionStatus status,
        Guid actorUserId,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (!await repository.TryDecideAsync(transaction, status, actorUserId, reason, DateTime.UtcNow, cancellationToken))
        {
            throw new TransactionNotPendingException();
        }
    }
}