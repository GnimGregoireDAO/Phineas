using FluentAssertions;
using Phineas.Application.Common.Models;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class TransactionRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task AddAsync_PersistsBothSubtypesWithReferences()
    {
        var (clientId, vehicleId, otherVehicleId, userId) = await SeedAsync();
        var direct = Direct(clientId, vehicleId, userId);
        var financing = new FinancingTransaction
        {
            ClientId = clientId,
            VehicleId = otherVehicleId,
            CreatedByUserId = userId,
            TotalAmount = 30_000m,
            Status = TransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            DownPayment = 5_000m,
            TermMonths = 60,
            InterestRate = 6.99m,
            Lender = "Banque Exemple"
        };

        await using (var context = fixture.CreateContext())
        {
            var repository = new TransactionRepository(context);
            await repository.AddAsync(direct, CancellationToken.None);
            await repository.AddAsync(financing, CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var readRepository = new TransactionRepository(readContext);
        var loadedDirect = await readRepository.GetByIdAsync(direct.Id, CancellationToken.None);
        var loadedFinancing = await readRepository.GetByIdAsync(financing.Id, CancellationToken.None);
        var byClient = await readRepository.SearchAsync(
            new TransactionSearchCriteria(null, clientId, null, new PageRequest()),
            CancellationToken.None);

        loadedDirect.Should().BeOfType<DirectTransaction>().Which.PaidAt.Should().BeNull();
        loadedDirect!.Client.Name.Should().Be("Client Transaction");
        loadedFinancing.Should().BeOfType<FinancingTransaction>().Which.TermMonths.Should().Be(60);
        byClient.TotalCount.Should().Be(2);
    }

    [PostgresFact]
    public async Task AddAsync_SecondPendingTransactionForVehicle_IsRejectedByTheDatabase()
    {
        var (clientId, vehicleId, _, userId) = await SeedAsync();

        await using (var context = fixture.CreateContext())
        {
            await new TransactionRepository(context).AddAsync(Direct(clientId, vehicleId, userId), CancellationToken.None);
        }

        await using var secondContext = fixture.CreateContext();
        var act = () => new TransactionRepository(secondContext).AddAsync(Direct(clientId, vehicleId, userId), CancellationToken.None);

        await act.Should().ThrowAsync<VehicleAlreadyInTransactionException>();
    }

    [PostgresFact]
    public async Task GetByPaymentIntentIdAsync_FindsTheDirectSale()
    {
        var (clientId, vehicleId, _, userId) = await SeedAsync();
        var direct = Direct(clientId, vehicleId, userId);
        direct.StripePaymentIntentId = $"pi_{Guid.NewGuid():N}";

        await using (var context = fixture.CreateContext())
        {
            await new TransactionRepository(context).AddAsync(direct, CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var found = await new TransactionRepository(readContext)
            .GetByPaymentIntentIdAsync(direct.StripePaymentIntentId, CancellationToken.None);

        found.Should().NotBeNull();
        found!.Id.Should().Be(direct.Id);
    }

    private static DirectTransaction Direct(Guid clientId, Guid vehicleId, Guid userId) =>
        new()
        {
            ClientId = clientId,
            VehicleId = vehicleId,
            CreatedByUserId = userId,
            TotalAmount = 25_000m,
            Status = TransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            PaymentMethod = PaymentMethods.StripeCard
        };

    private async Task<(Guid ClientId, Guid VehicleId, Guid OtherVehicleId, Guid UserId)> SeedAsync()
    {
        await using var context = fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N");
        var client = new Client { Name = "Client Transaction", Email = $"client_{suffix}@example.com" };
        var vehicle = NewVehicle($"{suffix}a");
        var otherVehicle = NewVehicle($"{suffix}b");
        var user = new AppUser
        {
            ClerkUserId = $"clerk_{suffix}",
            Email = $"user_{suffix}@test.local",
            DisplayName = "Test User"
        };
        context.Clients.Add(client);
        context.Vehicles.AddRange(vehicle, otherVehicle);
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();

        return (client.Id, vehicle.Id, otherVehicle.Id, user.Id);
    }

    private static Vehicle NewVehicle(string qrCode) =>
        new()
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 1000,
            Status = VehicleStatus.Available,
            QrCode = qrCode
        };
}