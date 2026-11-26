using FluentAssertions;
using Moq;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Transactions.Services;
using Phineas.Application.Transactions.Validators;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Application.Transactions;

public sealed class TransactionDecisionServiceTests
{
    private static readonly IReadOnlyCollection<string> DirectorRoles = [UserRoleNames.Director];

    private readonly Mock<ITransactionRepository> repository = new();
    private readonly Mock<ITransactionService> transactions = new();
    private readonly Mock<IVehicleStatusService> vehicleStatus = new();
    private readonly FakePaymentGateway payments = new();
    private readonly Guid directorId = Guid.NewGuid();

    public TransactionDecisionServiceTests()
    {
        repository
            .Setup(r => r.TryDecideAsync(
                It.IsAny<Transaction>(),
                It.IsAny<TransactionStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Fact]
    public async Task ApproveAsync_PaidSaleOnAvailableVehicle_ReservesThenSellsTheVehicle()
    {
        var transaction = Direct(VehicleStatus.Available, paid: true);

        await CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        repository.Verify(r => r.TryDecideAsync(
            transaction,
            TransactionStatus.Approved,
            directorId,
            null,
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);
        RequestedStatuses().Should().Equal(VehicleStatus.Reserved, VehicleStatus.Sold);
    }

    [Fact]
    public async Task ApproveAsync_ReservedVehicle_SellsItDirectly()
    {
        var transaction = Financing(VehicleStatus.Reserved);

        await CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        RequestedStatuses().Should().Equal(VehicleStatus.Sold);
    }

    [Fact]
    public async Task ApproveAsync_UnpaidDirectSaleWhileStripeEnabled_IsRefused()
    {
        var transaction = Direct(VehicleStatus.Available, paid: false);

        var act = () => CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        await act.Should().ThrowAsync<TransactionPaymentRequiredException>();
        VerifyNothingDecided();
    }

    [Fact]
    public async Task ApproveAsync_UnpaidDirectSaleWhileStripeDisabled_IsAllowed()
    {
        var transaction = Direct(VehicleStatus.Reserved, paid: false);
        payments.IsEnabled = false;

        await CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        RequestedStatuses().Should().Equal(VehicleStatus.Sold);
    }

    [Fact]
    public async Task ApproveAsync_AlreadyDecided_ThrowsNotPending()
    {
        var transaction = Financing(VehicleStatus.Reserved);
        transaction.Status = TransactionStatus.Rejected;

        var act = () => CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        await act.Should().ThrowAsync<TransactionNotPendingException>();
        VerifyNothingDecided();
    }

    [Fact]
    public async Task ApproveAsync_LostConcurrentDecision_ThrowsNotPendingWithoutTouchingTheVehicle()
    {
        var transaction = Financing(VehicleStatus.Reserved);
        repository
            .Setup(r => r.TryDecideAsync(
                It.IsAny<Transaction>(),
                It.IsAny<TransactionStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        await act.Should().ThrowAsync<TransactionNotPendingException>();
        vehicleStatus.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task ApproveAsync_VehicleBackInCleaning_ThrowsNotSellable()
    {
        var transaction = Financing(VehicleStatus.Cleaning);

        var act = () => CreateService().ApproveAsync(transaction.Id, directorId, DirectorRoles, CancellationToken.None);

        await act.Should().ThrowAsync<VehicleNotSellableException>();
        VerifyNothingDecided();
    }

    [Fact]
    public async Task ApproveAsync_UnknownTransaction_ThrowsNotFound()
    {
        var act = () => CreateService().ApproveAsync(Guid.NewGuid(), directorId, DirectorRoles, CancellationToken.None);

        await act.Should().ThrowAsync<TransactionNotFoundException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RejectAsync_BlankReason_ThrowsValidation(string reason)
    {
        var transaction = Financing(VehicleStatus.Reserved);

        var act = () => CreateService().RejectAsync(
            transaction.Id,
            new RejectTransactionRequest(reason),
            directorId,
            CancellationToken.None);

        await act.Should().ThrowAsync<RequestValidationException>();
        VerifyNothingDecided();
    }

    [Fact]
    public async Task RejectAsync_StoresTrimmedReasonAndLeavesTheVehicleAlone()
    {
        var transaction = Financing(VehicleStatus.Reserved);

        await CreateService().RejectAsync(
            transaction.Id,
            new RejectTransactionRequest("  Dossier incomplet  "),
            directorId,
            CancellationToken.None);

        repository.Verify(r => r.TryDecideAsync(
            transaction,
            TransactionStatus.Rejected,
            directorId,
            "Dossier incomplet",
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);
        vehicleStatus.Invocations.Should().BeEmpty();
    }

    private IEnumerable<VehicleStatus> RequestedStatuses() =>
        vehicleStatus.Invocations.Select(invocation => invocation.Arguments.OfType<ChangeVehicleStatusRequest>().Single().Status);

    private void VerifyNothingDecided()
    {
        repository.Verify(r => r.TryDecideAsync(
            It.IsAny<Transaction>(),
            It.IsAny<TransactionStatus>(),
            It.IsAny<Guid>(),
            It.IsAny<string?>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Never);
        vehicleStatus.Invocations.Should().BeEmpty();
    }

    private DirectTransaction Direct(VehicleStatus vehicleStatusValue, bool paid)
    {
        var transaction = new DirectTransaction
        {
            PaymentMethod = PaymentMethods.StripeCard,
            PaidAt = paid ? DateTime.UtcNow : null
        };

        return Register(transaction, vehicleStatusValue);
    }

    private FinancingTransaction Financing(VehicleStatus vehicleStatusValue) =>
        Register(new FinancingTransaction { DownPayment = 1_000m, TermMonths = 12, InterestRate = 5m, Lender = "Banque" }, vehicleStatusValue);

    private T Register<T>(T transaction, VehicleStatus vehicleStatusValue)
        where T : Transaction
    {
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            QrCode = "QR-DECISION",
            Status = vehicleStatusValue
        };
        transaction.Vehicle = vehicle;
        transaction.VehicleId = vehicle.Id;
        transaction.Status = TransactionStatus.Pending;
        transaction.TotalAmount = 10_000m;
        repository.Setup(r => r.GetByIdAsync(transaction.Id, It.IsAny<CancellationToken>())).ReturnsAsync(transaction);

        return transaction;
    }

    private TransactionDecisionService CreateService() =>
        new(
            repository.Object,
            transactions.Object,
            vehicleStatus.Object,
            payments,
            new RejectTransactionRequestValidator());
}