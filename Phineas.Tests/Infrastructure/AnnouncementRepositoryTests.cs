using FluentAssertions;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class AnnouncementRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task AddAsync_ThenGetById_ReturnsAnnouncement()
    {
        var (vehicleId, userId) = await SeedVehicleAndUserAsync();
        var announcement = NewAnnouncement(vehicleId, userId, AnnouncementStatus.Draft);

        await using (var context = fixture.CreateContext())
        {
            await new AnnouncementRepository(context).AddAsync(announcement, CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var loaded = await new AnnouncementRepository(readContext).GetByIdAsync(announcement.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Title.Should().Be("Honda Civic 2022");
        loaded.Status.Should().Be(AnnouncementStatus.Draft);
    }

    [PostgresFact]
    public async Task ListAsync_FiltersByVehicleAndStatus()
    {
        var (vehicleId, userId) = await SeedVehicleAndUserAsync();
        var (otherVehicleId, _) = await SeedVehicleAndUserAsync();

        await using (var context = fixture.CreateContext())
        {
            var repository = new AnnouncementRepository(context);
            await repository.AddAsync(NewAnnouncement(vehicleId, userId, AnnouncementStatus.Draft), CancellationToken.None);
            await repository.AddAsync(NewAnnouncement(vehicleId, userId, AnnouncementStatus.Published), CancellationToken.None);
            await repository.AddAsync(NewAnnouncement(otherVehicleId, userId, AnnouncementStatus.Draft), CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var readRepository = new AnnouncementRepository(readContext);

        var byVehicle = await readRepository.ListAsync(
            new AnnouncementSearchCriteria(null, vehicleId, new PageRequest()),
            CancellationToken.None);
        var draftsOfVehicle = await readRepository.ListAsync(
            new AnnouncementSearchCriteria(AnnouncementStatus.Draft, vehicleId, new PageRequest()),
            CancellationToken.None);

        byVehicle.TotalCount.Should().Be(2);
        draftsOfVehicle.Items.Should().ContainSingle().Which.Status.Should().Be(AnnouncementStatus.Draft);
    }

    private async Task<(Guid VehicleId, Guid UserId)> SeedVehicleAndUserAsync()
    {
        await using var context = fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N");
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 1000,
            Status = VehicleStatus.Available,
            QrCode = suffix
        };
        var user = new AppUser
        {
            ClerkUserId = $"clerk_{suffix}",
            Email = $"user_{suffix}@test.local",
            DisplayName = "Test User"
        };
        context.Vehicles.Add(vehicle);
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();

        return (vehicle.Id, user.Id);
    }

    private static Announcement NewAnnouncement(Guid vehicleId, Guid userId, AnnouncementStatus status) =>
        new()
        {
            VehicleId = vehicleId,
            CreatedByUserId = userId,
            Title = "Honda Civic 2022",
            Description = "Berline fiable.",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            PublishedAt = status == AnnouncementStatus.Published ? DateTime.UtcNow : null
        };
}