using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class VehicleDefectRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static async Task<PhineasDbContext> NewEmptyContextAsync(
        PostgresDatabaseFixture fixture)
    {
        var context = fixture.CreateContext();

        // The fixture is shared by the whole "postgres" collection: start clean so
        // no test depends on another one's data.
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE transactions, documents, announcements, vehicle_status_history, " +
            "vehicle_defects, vehicles, app_users CASCADE;");

        return context;
    }

    private static AppUser CreateActor(string displayName) => new()
    {
        ClerkUserId = Guid.NewGuid().ToString("N"),
        Email = $"{Guid.NewGuid():N}@example.test",
        DisplayName = displayName
    };

    private static Vehicle CreateVehicle() => new()
    {
        Make = "Toyota",
        Model = "Corolla",
        Year = 2023,
        Mileage = 12000,
        Status = VehicleStatus.InInspection,
        QrCode = Guid.NewGuid().ToString("N")
    };

    private static VehicleDefect CreateDefect(
        Guid vehicleId,
        Guid reportedById,
        DefectCategory category,
        DefectSeverity severity,
        string? note = null) =>
        new()
        {
            VehicleId = vehicleId,
            Category = category,
            Severity = severity,
            Note = note,
            ReportedById = reportedById,
            ReportedAt = DateTime.UtcNow.AddMinutes(-5)
        };

    [PostgresFact]
    public async Task Add_ThenGetEntry_ReturnsActorNames()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();
        var defect = CreateDefect(
            vehicle.Id,
            actor.Id,
            DefectCategory.Brakes,
            DefectSeverity.Critical,
            "grincement frein avant");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            defect.VehicleId = vehicle.Id;
            await new VehicleDefectRepository(context).AddAsync(defect, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var entry = await new VehicleDefectRepository(context).GetEntryByIdAsync(
                vehicle.Id,
                defect.Id,
                CancellationToken.None);

            entry.Should().NotBeNull();
            entry!.Category.Should().Be(DefectCategory.Brakes);
            entry.Severity.Should().Be(DefectSeverity.Critical);
            entry.ReportedByName.Should().Be("Alex Taylor");
            entry.ResolvedAt.Should().BeNull();
            entry.ResolvedByName.Should().BeNull();
        }
    }

    [PostgresFact]
    public async Task Resolve_SetsTimestampAndActor_AndKeepsTheRow()
    {
        var reporter = CreateActor("Alex Taylor");
        var resolver = CreateActor("Maria Lopez");
        var vehicle = CreateVehicle();
        Guid defectId;

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.AddRange(reporter, resolver);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            var repository = new VehicleDefectRepository(context);
            var defect = CreateDefect(vehicle.Id, reporter.Id, DefectCategory.Engine, DefectSeverity.Major);
            await repository.AddAsync(defect, CancellationToken.None);
            defectId = defect.Id;

            var tracked = await repository.GetByIdAsync(vehicle.Id, defect.Id, CancellationToken.None);
            await repository.ResolveAsync(tracked!, resolver.Id, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleDefectRepository(context);

            // History preserved: the row is still readable, dated and attributed.
            var entry = await repository.GetEntryByIdAsync(vehicle.Id, defectId, CancellationToken.None);
            entry!.ResolvedById.Should().Be(resolver.Id);
            entry.ResolvedByName.Should().Be("Maria Lopez");
            entry.ResolvedAt.Should().NotBeNull();

            var all = await repository.SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    null,
                    null,
                    DefectHistoryStatus.All,
                    new PageRequest(1, 20)),
                CancellationToken.None);
            all.TotalCount.Should().Be(1);

            var active = await repository.SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    null,
                    null,
                    DefectHistoryStatus.Active,
                    new PageRequest(1, 20)),
                CancellationToken.None);
            active.Items.Should().BeEmpty();

            var resolved = await repository.SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    null,
                    null,
                    DefectHistoryStatus.Resolved,
                    new PageRequest(1, 20)),
                CancellationToken.None);
            resolved.Items.Should().ContainSingle();
        }
    }

    [PostgresFact]
    public async Task Search_FiltersByCategoryAndSeverity()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            var repository = new VehicleDefectRepository(context);
            var rows = new[]
            {
                CreateDefect(vehicle.Id, actor.Id, DefectCategory.Brakes, DefectSeverity.Critical),
                CreateDefect(vehicle.Id, actor.Id, DefectCategory.Brakes, DefectSeverity.Minor),
                CreateDefect(vehicle.Id, actor.Id, DefectCategory.Engine, DefectSeverity.Critical)
            };

            foreach (var row in rows)
            {
                await repository.AddAsync(row, CancellationToken.None);
            }
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleDefectRepository(context);

            var brakesCritical = await repository.SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    DefectCategory.Brakes,
                    DefectSeverity.Critical,
                    DefectHistoryStatus.Active,
                    new PageRequest(1, 20)),
                CancellationToken.None);
            brakesCritical.TotalCount.Should().Be(1);

            var criticalOnly = await repository.SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    null,
                    DefectSeverity.Critical,
                    DefectHistoryStatus.Active,
                    new PageRequest(1, 20)),
                CancellationToken.None);
            criticalOnly.TotalCount.Should().Be(2);
        }
    }

    [PostgresFact]
    public async Task Search_ListsActiveFirstThenNewest()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            var repository = new VehicleDefectRepository(context);

            var older = CreateDefect(vehicle.Id, actor.Id, DefectCategory.Tires, DefectSeverity.Minor, "older");
            older.ReportedAt = DateTime.UtcNow.AddDays(-2);
            var newer = CreateDefect(vehicle.Id, actor.Id, DefectCategory.Body, DefectSeverity.Major, "newer");
            newer.ReportedAt = DateTime.UtcNow.AddDays(-1);

            await repository.AddAsync(older, CancellationToken.None);
            await repository.AddAsync(newer, CancellationToken.None);

            var trackedOlder = await repository.GetByIdAsync(vehicle.Id, older.Id, CancellationToken.None);
            await repository.ResolveAsync(trackedOlder!, actor.Id, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var result = await new VehicleDefectRepository(context).SearchAsync(
                new VehicleDefectFilter(
                    vehicle.Id,
                    null,
                    null,
                    DefectHistoryStatus.All,
                    new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Select(item => item.Note).Should().Equal("newer", "older");
        }
    }

    [PostgresFact]
    public async Task GetActive_ExcludesResolved()
    {
        var actor = CreateActor("Alex Taylor");
        var vehicle = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.Add(vehicle);
            await context.SaveChangesAsync();

            var repository = new VehicleDefectRepository(context);
            var active = CreateDefect(vehicle.Id, actor.Id, DefectCategory.Safety, DefectSeverity.Critical);
            var done = CreateDefect(vehicle.Id, actor.Id, DefectCategory.Safety, DefectSeverity.Minor);
            await repository.AddAsync(active, CancellationToken.None);
            await repository.AddAsync(done, CancellationToken.None);

            var trackedDone = await repository.GetByIdAsync(vehicle.Id, done.Id, CancellationToken.None);
            await repository.ResolveAsync(trackedDone!, actor.Id, CancellationToken.None);

            var activeOnly = await repository.GetActiveAsync(vehicle.Id, CancellationToken.None);

            activeOnly.Should().ContainSingle(entry => entry.Id == active.Id);
        }
    }

    [PostgresFact]
    public async Task GetById_ForAnotherVehicle_ReturnsNull()
    {
        var actor = CreateActor("Alex Taylor");
        var first = CreateVehicle();
        var second = CreateVehicle();

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            context.AppUsers.Add(actor);
            context.Vehicles.AddRange(first, second);
            await context.SaveChangesAsync();

            var repository = new VehicleDefectRepository(context);
            var defect = CreateDefect(first.Id, actor.Id, DefectCategory.Other, DefectSeverity.Minor);
            await repository.AddAsync(defect, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            // A defect id belonging to another vehicle must not leak: the vehicle id
            // is part of the lookup key.
            var entry = await new VehicleDefectRepository(context).GetByIdAsync(
                second.Id,
                (await context.VehicleDefects.AsNoTracking().Select(row => row.Id).FirstAsync()),
                CancellationToken.None);

            entry.Should().BeNull();
        }
    }
}
