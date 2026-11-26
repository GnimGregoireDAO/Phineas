using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class VehicleStatusRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static async Task<PhineasDbContext> NewEmptyContextAsync(
        PostgresDatabaseFixture fixture)
    {
        var context = fixture.CreateContext();

        // The fixture is shared by the whole "postgres" collection: start clean so
        // no test depends on another one's data.
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE transactions, documents, announcements, " +
            "vehicle_status_history, vehicle_defects, vehicles, app_users CASCADE;");

        return context;
    }

    private static AppUser CreateActor(string displayName) => new()
    {
        ClerkUserId = Guid.NewGuid().ToString("N"),
        Email = $"{Guid.NewGuid():N}@example.test",
        DisplayName = displayName
    };

    private static Vehicle CreateVehicle(VehicleStatus status = VehicleStatus.InInspection) => new()
    {
        Make = "Toyota",
        Model = "Corolla",
        Year = 2023,
        Mileage = 12000,
        Status = status,
        QrCode = Guid.NewGuid().ToString("N")
    };

    [PostgresFact]
    public async Task ChangeStatusAsync_WritesVehicleAndHistoryAtomically()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();
        }

        await using (var context = fixture.CreateContext())
        {
            var tracked = await context.Vehicles.SingleAsync(item => item.Id == vehicle.Id);
            await new VehicleStatusRepository(context).ChangeStatusAsync(
                tracked,
                VehicleStatus.Cleaning,
                actor.Id,
                "Wash scheduled",
                CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var stored = await context.Vehicles.AsNoTracking()
                .SingleAsync(item => item.Id == vehicle.Id);
            stored.Status.Should().Be(VehicleStatus.Cleaning);

            var history = await context.VehicleStatusHistory.AsNoTracking()
                .Where(row => row.VehicleId == vehicle.Id)
                .ToListAsync();
            history.Should().ContainSingle();
            history[0].PreviousStatus.Should().Be(VehicleStatus.InInspection);
            history[0].NewStatus.Should().Be(VehicleStatus.Cleaning);
            history[0].ChangedByUserId.Should().Be(actor.Id);
            history[0].Note.Should().Be("Wash scheduled");
            history[0].ChangedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(5));
        }
    }

    [PostgresFact]
    public async Task ChangeStatusAsync_ConcurrentUpdate_ThrowsConcurrencyException()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();
        }

        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var firstVehicle = await first.Vehicles.SingleAsync(item => item.Id == vehicle.Id);
        var secondVehicle = await second.Vehicles.SingleAsync(item => item.Id == vehicle.Id);

        await new VehicleStatusRepository(first).ChangeStatusAsync(
            firstVehicle,
            VehicleStatus.Cleaning,
            actor.Id,
            null,
            CancellationToken.None);

        var action = () => new VehicleStatusRepository(second).ChangeStatusAsync(
            secondVehicle,
            VehicleStatus.Available,
            actor.Id,
            null,
            CancellationToken.None);

        await action.Should().ThrowAsync<VehicleConcurrencyException>();

        await using (var context = fixture.CreateContext())
        {
            var stored = await context.Vehicles.AsNoTracking()
                .SingleAsync(item => item.Id == vehicle.Id);
            stored.Status.Should().Be(VehicleStatus.Cleaning);
        }
    }

    [PostgresFact]
    public async Task GetHistoryAsync_ReturnsNewestFirstAndPages()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle(VehicleStatus.InInspection);

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            for (var index = 0; index < 3; index++)
            {
                var tracked = await context.Vehicles.SingleAsync(item => item.Id == vehicle.Id);
                await new VehicleStatusRepository(context).ChangeStatusAsync(
                    tracked,
                    index == 0 ? VehicleStatus.Cleaning : VehicleStatus.Available,
                    actor.Id,
                    $"step {index}",
                    CancellationToken.None);
            }
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleStatusRepository(context);

            var firstPage = await repository.GetHistoryAsync(
                vehicle.Id,
                new PageRequest(1, 2),
                CancellationToken.None);

            firstPage.TotalCount.Should().Be(3);
            firstPage.Items.Should().HaveCount(2);
            firstPage.Items.Select(row => row.Note).Should().Equal("step 2", "step 1");
            firstPage.Items.Should().OnlyContain(row => row.ChangedByName == "Alex Taylor");

            var secondPage = await repository.GetHistoryAsync(
                vehicle.Id,
                new PageRequest(2, 2),
                CancellationToken.None);

            secondPage.Items.Should().ContainSingle();
            secondPage.Items[0].Note.Should().Be("step 0");
        }
    }

    [PostgresFact]
    public async Task GetHistoryAsync_UnknownVehicle_ReturnsEmptyPage()
    {
        await using var context = await NewEmptyContextAsync(fixture);

        var result = await new VehicleStatusRepository(context).GetHistoryAsync(
            Guid.NewGuid(),
            new PageRequest(1, 20),
            CancellationToken.None);

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }
}
