using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Seeders;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

/// <summary>
/// Guards the development seeder against a partial fixture set: a missing
/// showcase vehicle must never permanently suppress the 100-row fleet.
/// </summary>
public sealed class DevelopmentDataSeederTests : IAsyncLifetime
{
    private static readonly Guid FirstVehicleId =
        Guid.Parse("cf835658-654c-4bfb-904b-22a2c4b85231");
    private static readonly Guid SecondVehicleId =
        Guid.Parse("c2290a94-34b9-481e-b782-05e83325ca0d");

    private readonly SeederDatabaseFixture fixture = new();

    public async Task InitializeAsync() => await fixture.InitializeAsync();

    public async Task DisposeAsync() => await fixture.DisposeAsync();

    [PostgresFact]
    public async Task SeedAsync_CleanDatabase_InsertsTwoShowcaseVehiclesAndTheFleet()
    {
        var owner = await SeedOwnerAsync();

        await using var context = fixture.CreateContext();
        await new DevelopmentDataSeeder(context, Environment()).SeedAsync(owner, CancellationToken.None);

        (await context.Vehicles.CountAsync()).Should().Be(102);
        (await context.VehicleStatusHistory.CountAsync()).Should().Be(101);
    }

    [PostgresFact]
    public async Task SeedAsync_Twice_InsertsTheFixturesOnlyOnce()
    {
        var owner = await SeedOwnerAsync();

        await SeedAsync(owner);
        await SeedAsync(owner);

        await using var verify = fixture.CreateContext();

        (await verify.Vehicles.CountAsync()).Should().Be(102);
    }

    // Reported symptom: two cars only, because the showcase that the guard tests
    // for disappeared and the next run bailed out before inserting the fleet.
    [PostgresFact]
    public async Task SeedAsync_FirstShowcaseVehicleMissing_RestoresItAndTheFleet()
    {
        var owner = await SeedOwnerAsync();
        await SeedAsync(owner);

        await DeleteShowcaseAsync(FirstVehicleId);
        (await CountVehiclesAsync()).Should().BeLessThan(102);

        await SeedAsync(owner);

        await using var verify = fixture.CreateContext();
        var count = await verify.Vehicles.CountAsync();

        count.Should().Be(102);
        (await verify.Vehicles.AnyAsync(vehicle => vehicle.Id == FirstVehicleId))
            .Should().BeTrue();
        (await CountAsync(
            $"SELECT count(*) FROM vehicle_status_history WHERE vehicle_id = '{FirstVehicleId}'"))
            .Should().Be(1);
    }

    [PostgresFact]
    public async Task SeedAsync_SecondShowcaseVehicleMissing_RestoresItWithoutDuplicatingTheFleet()
    {
        var owner = await SeedOwnerAsync();
        await SeedAsync(owner);

        await DeleteShowcaseAsync(SecondVehicleId);
        (await CountVehiclesAsync()).Should().BeLessThan(102);

        await SeedAsync(owner);

        await using var verify = fixture.CreateContext();

        (await verify.Vehicles.CountAsync()).Should().Be(102);
    }

    // The realistic interrupted state: the transaction committed the showcase and
    // the client row but died partway through the catalogue. Repair must add the
    // missing rows once, without duplicating those already present.
    [PostgresFact]
    public async Task SeedAsync_PartialCataloguePresent_RestoresTheFullCatalogue()
    {
        var owner = await SeedOwnerAsync();
        await SeedAsync(owner);

        var fleetIds = await FleetIdsAsync();
        fleetIds.Should().HaveCount(100);

        // Drop every other fleet row through raw SQL: no application path can do
        // it, which is exactly why this state needs a repair in the seeder.
        foreach (var id in fleetIds.Where((_, index) => index % 2 == 0))
        {
            await fixture.ExecuteSqlAsync(
                $"DELETE FROM vehicle_status_history WHERE vehicle_id = '{id}';" +
                $"DELETE FROM vehicles WHERE id = '{id}';");
        }

        (await CountVehiclesAsync()).Should().Be(52);

        await SeedAsync(owner);

        (await CountVehiclesAsync()).Should().Be(102);
    }

    [PostgresFact]
    public async Task SeedAsync_FleetHistoryMissing_RestoresItWithoutDuplicatingVehicles()
    {
        var owner = await SeedOwnerAsync();
        await SeedAsync(owner);

        var fleetVehicleId = await FleetVehicleIdAsync();
        await fixture.ExecuteSqlAsync(
            $"DELETE FROM vehicle_status_history WHERE vehicle_id = '{fleetVehicleId}';");

        await SeedAsync(owner);
        await SeedAsync(owner);

        (await CountVehiclesAsync()).Should().Be(102);
        (await CountAsync(
            $"SELECT count(*) FROM vehicle_status_history WHERE vehicle_id = '{fleetVehicleId}'"))
            .Should().Be(1);
    }

    // Documents the current completeness check: it counts vehicles, not rows,
    // so a partially restored catalogue still looks "complete" to it.
    [PostgresFact]
    public async Task SeedAsync_CompletenessCheck_CountsOnlyTheTwoShowcaseVehicles()
    {
        var owner = await SeedOwnerAsync();
        await SeedAsync(owner);

        var showcaseCount = await CountAsync(
            $"SELECT count(*) FROM vehicles WHERE id IN ('{FirstVehicleId}', '{SecondVehicleId}')");

        showcaseCount.Should().Be(2);
    }

    [PostgresFact]
    public async Task SeedAsync_NonDevelopmentEnvironment_DoesNothing()
    {
        var owner = await SeedOwnerAsync();

        await using var context = fixture.CreateContext();
        await new DevelopmentDataSeeder(context, HostingEnvironment("Production"))
            .SeedAsync(owner, CancellationToken.None);

        (await context.Vehicles.CountAsync()).Should().Be(0);
    }

    [PostgresFact]
    public async Task SeedAsync_UnknownOwner_Throws()
    {
        await using var context = fixture.CreateContext();
        var seed = () => new DevelopmentDataSeeder(context, Environment())
            .SeedAsync(Guid.NewGuid(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(seed);
    }

    private async Task<int> CountVehiclesAsync()
    {
        await using var context = fixture.CreateContext();
        return await context.Vehicles.CountAsync();
    }

    private async Task<int> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private async Task<Guid> FleetVehicleIdAsync()
    {
        var ids = await FleetIdsAsync();
        return ids[0];
    }

    private async Task<IReadOnlyList<Guid>> FleetIdsAsync()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id FROM vehicles WHERE qr_code LIKE 'PHINEAS-SEED-FLEET-%' ORDER BY qr_code";
        var ids = new List<Guid>();

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }

    // Deletes a showcase vehicle the way an operator would have to in SQL: its
    // dependent rows first. This is the only way the guard loses its anchor.
    private async Task DeleteShowcaseAsync(Guid vehicleId) =>
        await fixture.ExecuteSqlAsync(
            $"DELETE FROM document_access_logs WHERE document_id IN " +
            $"(SELECT id FROM documents WHERE vehicle_id = '{vehicleId}' " +
            $"OR transaction_id IN (SELECT id FROM transactions WHERE vehicle_id = '{vehicleId}'));" +
            $"DELETE FROM documents WHERE vehicle_id = '{vehicleId}' " +
            $"OR transaction_id IN (SELECT id FROM transactions WHERE vehicle_id = '{vehicleId}');" +
            $"DELETE FROM installments WHERE financing_transaction_id IN " +
            $"(SELECT id FROM transactions WHERE vehicle_id = '{vehicleId}');" +
            $"DELETE FROM announcements WHERE vehicle_id = '{vehicleId}';" +
            $"DELETE FROM transactions WHERE vehicle_id = '{vehicleId}';" +
            $"DELETE FROM vehicle_status_history WHERE vehicle_id = '{vehicleId}';" +
            $"DELETE FROM vehicles WHERE id = '{vehicleId}';");

    private async Task SeedAsync(Guid owner)
    {
        await using var context = fixture.CreateContext();
        await new DevelopmentDataSeeder(context, Environment())
            .SeedAsync(owner, CancellationToken.None);
    }

    private async Task<Guid> SeedOwnerAsync()
    {
        await using var context = fixture.CreateContext();
        var owner = new AppUser
        {
            ClerkUserId = $"clerk_seeder_{Guid.NewGuid():N}",
            Email = $"seeder_{Guid.NewGuid():N}@test.local",
            DisplayName = "Seeder Owner",
            IsActive = true,
            Roles = [await context.Roles.SingleAsync(role => role.Name == UserRoleNames.Director)]
        };
        context.AppUsers.Add(owner);
        await context.SaveChangesAsync();

        return owner.Id;
    }

    private static IHostEnvironment Environment() => HostingEnvironment("Development");

    private static IHostEnvironment HostingEnvironment(string environment) =>
        new TestingHostEnvironment(environment);

    private sealed class TestingHostEnvironment(string environment) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environment;
        public string ApplicationName { get; set; } = "Phineas.Tests";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
