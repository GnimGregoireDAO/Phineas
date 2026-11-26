using FluentAssertions;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class VehicleDescriptionTranslationRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task SaveAsync_KeepsOneRowPerVehicleAndLanguage()
    {
        var vehicleId = await SeedVehicleAsync();

        await using (var context = fixture.CreateContext())
        {
            await new VehicleDescriptionTranslationRepository(context)
                .SaveAsync(vehicleId, "en", "HASH1", "First", CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            await new VehicleDescriptionTranslationRepository(context)
                .SaveAsync(vehicleId, "en", "HASH2", "Second", CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var repository = new VehicleDescriptionTranslationRepository(readContext);
        var english = await repository.GetAsync(vehicleId, "en", CancellationToken.None);
        var spanish = await repository.GetAsync(vehicleId, "es", CancellationToken.None);

        english.Should().NotBeNull();
        english!.SourceHash.Should().Be("HASH2");
        english.Text.Should().Be("Second");
        spanish.Should().BeNull();
    }

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var context = fixture.CreateContext();
        var vehicle = new Vehicle
        {
            Make = "Mazda",
            Model = "3",
            Year = 2020,
            Mileage = 40000,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N"),
            Description = "Véhicule propre."
        };
        context.Vehicles.Add(vehicle);
        await context.SaveChangesAsync();

        return vehicle.Id;
    }
}