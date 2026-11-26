using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class TransactionDecisionRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task TryDecideAsync_OnlyTheFirstDecisionWins()
    {
        var (transactionId, deciderId) = await SeedPendingAsync();

        bool first;
        await using (var context = fixture.CreateContext())
        {
            var repository = new TransactionRepository(context);
            var transaction = await repository.GetByIdAsync(transactionId, CancellationToken.None);
            first = await repository.TryDecideAsync(
                transaction!,
                TransactionStatus.Rejected,
                deciderId,
                "Dossier incomplet",
                DateTime.UtcNow,
                CancellationToken.None);
            transaction!.Status.Should().Be(TransactionStatus.Rejected);
        }

        bool second;
        await using (var context = fixture.CreateContext())
        {
            var repository = new TransactionRepository(context);
            var stale = await repository.GetByIdAsync(transactionId, CancellationToken.None);
            stale!.Status = TransactionStatus.Pending;
            second = await repository.TryDecideAsync(
                stale,
                TransactionStatus.Approved,
                deciderId,
                null,
                DateTime.UtcNow,
                CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var stored = await new TransactionRepository(readContext).GetByIdAsync(transactionId, CancellationToken.None);

        first.Should().BeTrue();
        second.Should().BeFalse();
        stored!.Status.Should().Be(TransactionStatus.Rejected);
        stored.DecidedByUserId.Should().Be(deciderId);
        stored.DecisionAt.Should().NotBeNull();
        stored.RejectionReason.Should().Be("Dossier incomplet");
    }

    private async Task<(Guid TransactionId, Guid DeciderId)> SeedPendingAsync()
    {
        await using var context = fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N");
        var client = new Client { Name = "Client Décision", Email = $"decision_{suffix}@example.com" };
        var vehicle = new Vehicle
        {
            Make = "Toyota",
            Model = "Corolla",
            Year = 2021,
            Mileage = 5000,
            Status = VehicleStatus.Reserved,
            QrCode = suffix
        };
        var user = new AppUser
        {
            ClerkUserId = $"clerk_{suffix}",
            Email = $"director_{suffix}@test.local",
            DisplayName = "Director"
        };
        var transaction = new DirectTransaction
        {
            Client = client,
            Vehicle = vehicle,
            CreatedByUser = user,
            TotalAmount = 20_000m,
            Status = TransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            PaymentMethod = PaymentMethods.StripeCard
        };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();

        return (transaction.Id, user.Id);
    }
}