using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Transactions.Services;
using Phineas.Application.Transactions.Validators;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Application.Transactions;

public sealed class TransactionServiceTests
{
    private readonly Mock<ITransactionRepository> repository = new();
    private readonly Mock<IClientRepository> clients = new();
    private readonly Mock<IVehicleRepository> vehicles = new();
    private readonly FakePaymentGateway payments = new();
    private readonly Client client = new() { Name = "Client Alpha", Email = "alpha@example.com" };
    private readonly Vehicle vehicle = new()
    {
        Make = "Honda",
        Model = "Civic",
        Year = 2022,
        QrCode = "QR-TEST",
        Status = VehicleStatus.Available
    };
    private readonly Guid actorUserId = Guid.NewGuid();

    public TransactionServiceTests()
    {
        clients.Setup(r => r.GetByIdAsync(client.Id, It.IsAny<CancellationToken>())).ReturnsAsync(client);
        vehicles.Setup(r => r.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>())).ReturnsAsync(vehicle);
    }

    [Fact]
    public async Task CreateAsync_Direct_SavesUnpaidPendingStripeSaleForActor()
    {
        Transaction? saved = null;
        repository
            .Setup(r => r.AddAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()))
            .Callback<Transaction, CancellationToken>((transaction, _) => saved = transaction)
            .Returns(Task.CompletedTask);

        var response = await CreateService().CreateAsync(
            new CreateTransactionRequest(client.Id, vehicle.Id, TransactionKind.Direct, 25_000m, null),
            actorUserId,
            CancellationToken.None);

        var direct = saved.Should().BeOfType<DirectTransaction>().Subject;
        direct.Status.Should().Be(TransactionStatus.Pending);
        direct.CreatedByUserId.Should().Be(actorUserId);
        direct.PaymentMethod.Should().Be(PaymentMethods.StripeCard);
        direct.PaidAt.Should().NotBeNull();
        direct.PaidAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMilliseconds(1000));
        response.Kind.Should().Be(TransactionKind.Direct);
        response.ClientName.Should().Be("Client Alpha");
        response.VehicleLabel.Should().Be("2022 Honda Civic");
        response.Payment!.IsPaid.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_Financing_StoresProvidedTermsOnly()
    {
        Transaction? saved = null;
        repository
            .Setup(r => r.AddAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()))
            .Callback<Transaction, CancellationToken>((transaction, _) => saved = transaction)
            .Returns(Task.CompletedTask);

        var response = await CreateService().CreateAsync(
            new CreateTransactionRequest(
                client.Id,
                vehicle.Id,
                TransactionKind.Financing,
                30_000m,
                new FinancingDetails(5_000m, 60, 6.99m, "  Banque Exemple ")),
            actorUserId,
            CancellationToken.None);

        var financing = saved.Should().BeOfType<FinancingTransaction>().Subject;
        financing.DownPayment.Should().Be(5_000m);
        financing.TermMonths.Should().Be(60);
        financing.InterestRate.Should().Be(6.99m);
        financing.Lender.Should().Be("Banque Exemple");
        financing.Installments.Should().BeEmpty();
        response.Financing.Should().NotBeNull();
        response.Payment.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_UnknownClient_ThrowsReferenceNotFound()
    {
        var act = () => CreateService().CreateAsync(
            new CreateTransactionRequest(Guid.NewGuid(), vehicle.Id, TransactionKind.Direct, 1_000m, null),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<TransactionReferenceNotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_SoldVehicle_ThrowsNotSellable()
    {
        vehicle.Status = VehicleStatus.Sold;

        var act = () => CreateService().CreateAsync(
            new CreateTransactionRequest(client.Id, vehicle.Id, TransactionKind.Direct, 1_000m, null),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<VehicleNotSellableException>();
    }

    [Fact]
    public async Task CreateAsync_VehicleWithPendingTransaction_ThrowsConflict()
    {
        repository
            .Setup(r => r.HasOpenTransactionForVehicleAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => CreateService().CreateAsync(
            new CreateTransactionRequest(client.Id, vehicle.Id, TransactionKind.Direct, 1_000m, null),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<VehicleAlreadyInTransactionException>();
        repository.Verify(r => r.AddAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(TransactionKind.Financing, false)]
    [InlineData(TransactionKind.Direct, true)]
    public async Task CreateAsync_KindAndDetailsMismatch_ThrowsValidation(TransactionKind kind, bool withFinancing)
    {
        var act = () => CreateService().CreateAsync(
            new CreateTransactionRequest(
                client.Id,
                vehicle.Id,
                kind,
                10_000m,
                withFinancing ? new FinancingDetails(1_000m, 12, 5m, "Banque") : null),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<RequestValidationException>();
    }

    [Fact]
    public async Task CreateAsync_DownPaymentNotLowerThanAmount_ThrowsValidation()
    {
        var act = () => CreateService().CreateAsync(
            new CreateTransactionRequest(
                client.Id,
                vehicle.Id,
                TransactionKind.Financing,
                10_000m,
                new FinancingDetails(10_000m, 12, 5m, "Banque")),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<RequestValidationException>();
    }

    [Fact]
    public async Task StartPaymentAsync_PendingDirect_StoresIntentAndReturnsClientSecret()
    {
        var direct = PendingDirect(25_000m);

        var session = await CreateService().StartPaymentAsync(direct.Id, CancellationToken.None);

        session.ClientSecret.Should().Be($"pi_{direct.Id:N}_secret_fake");
        session.PublishableKey.Should().Be("pk_test_fake");
        session.AmountInCents.Should().Be(2_500_000);
        direct.StripePaymentIntentId.Should().Be($"pi_{direct.Id:N}");
        repository.Verify(r => r.UpdateAsync(direct, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartPaymentAsync_FinancingTransaction_IsNotAllowed()
    {
        var financing = new FinancingTransaction
        {
            Status = TransactionStatus.Pending,
            TotalAmount = 1_000m,
            Lender = "Banque"
        };
        repository.Setup(r => r.GetByIdAsync(financing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(financing);

        var act = () => CreateService().StartPaymentAsync(financing.Id, CancellationToken.None);

        await act.Should().ThrowAsync<PaymentNotAllowedException>();
    }

    [Fact]
    public async Task StartPaymentAsync_GatewayDisabled_ThrowsUnavailable()
    {
        var direct = PendingDirect(1_000m);
        payments.IsEnabled = false;

        var act = () => CreateService().StartPaymentAsync(direct.Id, CancellationToken.None);

        await act.Should().ThrowAsync<PaymentProviderUnavailableException>();
        payments.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task HandlePaymentWebhookAsync_MatchingAmount_MarksTransactionPaid()
    {
        var direct = PendingDirect(25_000m);
        direct.StripePaymentIntentId = "pi_test";
        repository
            .Setup(r => r.GetByPaymentIntentIdAsync("pi_test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(direct);

        await CreateService().HandlePaymentWebhookAsync(
            FakePaymentGateway.SucceededPayload("pi_test", 2_500_000),
            FakePaymentGateway.ValidSignature,
            CancellationToken.None);

        direct.PaidAt.Should().NotBeNull();
        repository.Verify(r => r.UpdateAsync(direct, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandlePaymentWebhookAsync_AmountMismatch_LeavesTransactionUnpaid()
    {
        var direct = PendingDirect(25_000m);
        repository
            .Setup(r => r.GetByPaymentIntentIdAsync("pi_test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(direct);

        await CreateService().HandlePaymentWebhookAsync(
            FakePaymentGateway.SucceededPayload("pi_test", 100),
            FakePaymentGateway.ValidSignature,
            CancellationToken.None);

        direct.PaidAt.Should().BeNull();
        repository.Verify(r => r.UpdateAsync(It.IsAny<Transaction>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandlePaymentWebhookAsync_InvalidSignature_Throws()
    {
        var act = () => CreateService().HandlePaymentWebhookAsync(
            FakePaymentGateway.SucceededPayload("pi_test", 100),
            "forged",
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidPaymentWebhookException>();
    }

    private DirectTransaction PendingDirect(decimal amount)
    {
        var direct = new DirectTransaction
        {
            PaymentMethod = PaymentMethods.StripeCard,
            Status = TransactionStatus.Pending,
            TotalAmount = amount,
            ClientId = client.Id,
            VehicleId = vehicle.Id,
            Client = client,
            Vehicle = vehicle,
            CreatedAt = DateTime.UtcNow
        };
        repository.Setup(r => r.GetByIdAsync(direct.Id, It.IsAny<CancellationToken>())).ReturnsAsync(direct);

        return direct;
    }

    private TransactionService CreateService() =>
        new(
            repository.Object,
            clients.Object,
            vehicles.Object,
            payments,
            new CreateTransactionRequestValidator(),
            NullLogger<TransactionService>.Instance);
}