using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests;

// Partage la collection « postgres » pour ne pas migrer la base en parallele
// avec les tests du fixture PostgresDatabaseFixture.
[Collection("postgres")]
public class DashboardReadRepositoryTests
{
    private readonly string connectionString =
        Environment.GetEnvironmentVariable("PHINEAS_TEST_CONNECTION") ??
        "Host=localhost;Port=5432;Database=phineas_test;Username=postgres;Password=postgres";

    [Fact]
    public async Task CountAndRecentChanges_AreFilteredAndOrdered()
    {
        await using var provider = await CreateProviderAsync();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var user = new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "dash@example.com", DisplayName = "Vega" };
        var corolla = NewVehicle("Toyota", "Corolla", 2021, VehicleStatus.Cleaning);
        var civic = NewVehicle("Honda", "Civic", 2019, VehicleStatus.Sold);
        var accord = NewVehicle("Honda", "Accord", 2020, VehicleStatus.Cleaning);
        context.AddRange(user, corolla, civic, accord);
        var now = DateTime.UtcNow;
        context.VehicleStatusHistory.AddRange(
            History(corolla, user, VehicleStatus.InInspection, VehicleStatus.Cleaning, now.AddMinutes(-5)),
            History(civic, user, VehicleStatus.Reserved, VehicleStatus.Sold, now.AddMinutes(-1)),
            History(accord, user, VehicleStatus.InInspection, VehicleStatus.Cleaning, now.AddMinutes(-10)));
        await context.SaveChangesAsync();

        var repository = new DashboardReadRepository(context);
        VehicleStatus[] mechanicStatuses = [VehicleStatus.InInspection, VehicleStatus.Cleaning];

        var counts = await repository.CountVehiclesByStatusAsync(mechanicStatuses, CancellationToken.None);
        var allChanges = await repository.GetRecentChangesAsync(Enum.GetValues<VehicleStatus>(), 2, CancellationToken.None);
        var mechanicChanges = await repository.GetRecentChangesAsync(mechanicStatuses, 10, CancellationToken.None);

        counts.Should().ContainSingle().Which.Count.Should().Be(2);
        allChanges.Select(change => change.VehicleLabel).Should().Equal("2019 Honda Civic", "2021 Toyota Corolla");
        allChanges[0].ChangedByName.Should().Be("Vega");
        mechanicChanges.Should().HaveCount(2).And.OnlyContain(change => change.NewStatus == VehicleStatus.Cleaning);
    }

    private static Vehicle NewVehicle(string make, string model, int year, VehicleStatus status) =>
        new() { Make = make, Model = model, Year = year, Status = status, QrCode = Guid.NewGuid().ToString() };

    private static VehicleStatusHistory History(
        Vehicle vehicle, AppUser user, VehicleStatus previous, VehicleStatus next, DateTime changedAt) =>
        new() { VehicleId = vehicle.Id, ChangedByUserId = user.Id, PreviousStatus = previous, NewStatus = next, ChangedAt = changedAt };

    private async Task<ServiceProvider> CreateProviderAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<PhineasDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        var provider = services.BuildServiceProvider();

        await using var setupScope = provider.CreateAsyncScope();
        var setupContext = setupScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        await setupContext.Database.MigrateAsync();
        await setupContext.Database.ExecuteSqlRawAsync("TRUNCATE app_users, vehicles CASCADE;");

        return provider;
    }
}
