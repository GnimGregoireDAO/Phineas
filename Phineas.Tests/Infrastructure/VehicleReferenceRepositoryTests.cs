using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Entities;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class VehicleReferenceRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static async Task<PhineasDbContext> NewEmptyContextAsync(
        PostgresDatabaseFixture fixture)
    {
        var context = fixture.CreateContext();

        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE transactions, documents, announcements, vehicle_status_history, " +
            "vehicle_defects, vehicles, vehicle_models, vehicle_makes, app_users CASCADE;");

        return context;
    }

    private static VehicleMake CreateMake(string name) => new()
    {
        Name = name,
        NormalizedName = Phineas.Domain.Rules.ReferenceNameRules.NormalizeKey(name),
        Source = ReferenceSource.System,
        CreatedAt = DateTime.UtcNow
    };

    [PostgresFact]
    public async Task GetByKey_IsCaseInsensitive()
    {
        var make = CreateMake("Honda");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            await new VehicleReferenceRepository(context).AddMakeAsync(make, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            // « HONDA » resolves onto « Honda »: that is the whole point of the key.
            var found = await new VehicleReferenceRepository(context).GetMakeByKeyAsync(
                "HONDA",
                CancellationToken.None);

            found.Should().NotBeNull();
            found!.Id.Should().Be(make.Id);
            found.Name.Should().Be("Honda");
        }
    }

    [PostgresFact]
    public async Task MarkUsedThenUnused_TracksCounts()
    {
        var make = CreateMake("Toyota");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleReferenceRepository(context);
            await repository.AddMakeAsync(make, CancellationToken.None);

            var model = new VehicleModel
            {
                MakeId = make.Id,
                Name = "Corolla",
                NormalizedName = Phineas.Domain.Rules.ReferenceNameRules.NormalizeKey("Corolla"),
                Source = ReferenceSource.System,
                CreatedAt = DateTime.UtcNow
            };
            await repository.AddModelAsync(model, CancellationToken.None);

            await repository.MarkUsedAsync(make.Id, model.Id, CancellationToken.None);
            await repository.MarkUsedAsync(make.Id, model.Id, CancellationToken.None);
            await repository.MarkUnusedAsync(make.Id, model.Id, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var storedMake = await context.VehicleMakes.AsNoTracking().SingleAsync();
            var storedModel = await context.VehicleModels.AsNoTracking().SingleAsync();

            storedMake.UsedCount.Should().Be(1);
            storedModel.UsedCount.Should().Be(1);
        }
    }

    [PostgresFact]
    public async Task ReassignVehicles_MovesRows_AndDeactivateHidesTheSource()
    {
        var actor = new AppUser
        {
            ClerkUserId = Guid.NewGuid().ToString("N"),
            Email = $"{Guid.NewGuid():N}@example.test",
            DisplayName = "Alex Taylor"
        };

        // One entry only: the unique key forbids storing both spellings, which is
        // exactly what the normalization buys.
        var stored = CreateMake("HONDA");
        var target = CreateMake("Toyota");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleReferenceRepository(context);
            context.AppUsers.Add(actor);
            await repository.AddMakeAsync(stored, CancellationToken.None);
            await repository.AddMakeAsync(target, CancellationToken.None);

            // Whatever the casing typed by a human, the lookup finds the row.
            var byTypedCasing = await repository.GetMakeByKeyAsync(
                Phineas.Domain.Rules.ReferenceNameRules.NormalizeKey("honda"),
                CancellationToken.None);
            byTypedCasing.Should().NotBeNull();
            byTypedCasing!.Id.Should().Be(stored.Id);

            context.Vehicles.Add(new Vehicle
            {
                Make = "HONDA",
                Model = "Civic",
                Year = 2021,
                Mileage = 1000,
                Status = VehicleStatus.Available,
                QrCode = Guid.NewGuid().ToString("N"),
                MakeId = stored.Id
            });
            await context.SaveChangesAsync();

            await repository.ReassignVehiclesAsync(
                stored.Id,
                target.Id,
                VehicleReferenceTable.Make,
                CancellationToken.None);

            var reassigned = await context.Vehicles.AsNoTracking().SingleAsync();
            reassigned.MakeId.Should().Be(target.Id);

            await repository.DeactivateAsync(
                stored.Id,
                VehicleReferenceTable.Make,
                CancellationToken.None);

            var deactivated = await repository.GetMakesAsync(0, 20, false, CancellationToken.None);
            deactivated.Should().OnlyContain(make => make.Id == target.Id);

            var withInactive = await repository.GetMakesAsync(0, 20, true, CancellationToken.None);
            withInactive.Should().HaveCount(2);
        }
    }

    [PostgresFact]
    public async Task MoveModelToMake_ReassignsTheParent()
    {
        var honda = CreateMake("Honda");
        var toyota = CreateMake("Toyota");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleReferenceRepository(context);
            await repository.AddMakeAsync(honda, CancellationToken.None);
            await repository.AddMakeAsync(toyota, CancellationToken.None);

            var model = new VehicleModel
            {
                MakeId = honda.Id,
                Name = "Accord",
                NormalizedName = Phineas.Domain.Rules.ReferenceNameRules.NormalizeKey("Accord"),
                Source = ReferenceSource.System,
                CreatedAt = DateTime.UtcNow
            };
            await repository.AddModelAsync(model, CancellationToken.None);

            await repository.MoveModelToMakeAsync(model.Id, toyota.Id, CancellationToken.None);

            var moved = await context.VehicleModels.AsNoTracking().SingleAsync();
            moved.MakeId.Should().Be(toyota.Id);
        }
    }
}
