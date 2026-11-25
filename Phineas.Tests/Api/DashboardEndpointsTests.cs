using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

/// <summary>
/// Acceptance tests for the role-aware dashboard summary. Vehicles and status
/// history are inserted straight through the DbContext because the HTTP surface
/// does not create them.
/// </summary>
[Collection("api")]
public sealed class DashboardEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    private static readonly VehicleStatus[] AllStatuses = Enum.GetValues<VehicleStatus>();
    private static readonly string[] AllStatusNames = AllStatuses.Select(status => status.ToString()).ToArray();

    [PostgresFact]
    public async Task GetSummary_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync("/api/v1/dashboard");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task GetSummary_AsAuthenticatedUserWithoutProfile_IsForbidden()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard")
                .AsUser("clerk_ghost", "ghost@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task GetSummary_AsDirector_ReturnsEveryStatusWithCountsAndRecentChanges()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);
        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        var inspectionVehicle = await SeedVehicleWithHistoryAsync(
            factory, director,
            VehicleStatus.Available, VehicleStatus.InInspection, baseTime,
            make: "Honda", model: "Civic", year: 2021);
        await SeedVehicleAsync(factory, VehicleStatus.InInspection);
        await SeedVehicleWithHistoryAsync(
            factory, director,
            VehicleStatus.InInspection, VehicleStatus.Cleaning, baseTime.AddHours(-1));
        await SeedVehicleWithHistoryAsync(
            factory, director,
            VehicleStatus.Cleaning, VehicleStatus.Available, baseTime.AddHours(-2));
        await SeedVehicleWithHistoryAsync(
            factory, director,
            VehicleStatus.Available, VehicleStatus.Reserved, baseTime.AddHours(-3));
        await SeedVehicleWithHistoryAsync(
            factory, director,
            VehicleStatus.Reserved, VehicleStatus.Sold, baseTime.AddHours(-4));

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard")
                .AsUser("clerk_director", "director@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        var byStatus = document.RootElement.GetProperty("vehiclesByStatus").EnumerateArray().ToList();

        byStatus.Select(entry => entry.GetProperty("status").GetString())
            .Should().Equal(AllStatusNames);
        CountOf(byStatus, nameof(VehicleStatus.InInspection)).Should().Be(2);
        CountOf(byStatus, nameof(VehicleStatus.Cleaning)).Should().Be(1);
        CountOf(byStatus, nameof(VehicleStatus.Available)).Should().Be(1);
        CountOf(byStatus, nameof(VehicleStatus.Reserved)).Should().Be(1);
        CountOf(byStatus, nameof(VehicleStatus.Sold)).Should().Be(1);

        document.RootElement.GetProperty("totalVehicles").GetInt32().Should().Be(6);

        var changes = document.RootElement.GetProperty("recentStatusChanges").EnumerateArray().ToList();
        changes.Should().HaveCount(5);
        changes.Select(change => change.GetProperty("changedAt").GetDateTimeOffset())
            .Should().BeInDescendingOrder();

        var newest = changes[0];
        newest.GetProperty("vehicleId").GetGuid().Should().Be(inspectionVehicle.Id);
        newest.GetProperty("vehicleLabel").GetString().Should().Be("2021 Honda Civic");
        newest.GetProperty("previousStatus").GetString().Should().Be(nameof(VehicleStatus.Available));
        newest.GetProperty("newStatus").GetString().Should().Be(nameof(VehicleStatus.InInspection));
        newest.GetProperty("changedByName").GetString().Should().Be("director");
    }

    [PostgresFact]
    public async Task GetSummary_AsSalesAdvisor_ReturnsEveryStatus()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync(
            "clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        await SeedVehicleAsync(factory, VehicleStatus.Available);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard")
                .AsUser("clerk_advisor", "advisor@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        var byStatus = document.RootElement.GetProperty("vehiclesByStatus").EnumerateArray().ToList();

        byStatus.Select(entry => entry.GetProperty("status").GetString())
            .Should().Equal(AllStatusNames);
        CountOf(byStatus, nameof(VehicleStatus.Available)).Should().Be(1);
        CountOf(byStatus, nameof(VehicleStatus.Sold)).Should().Be(0);
        document.RootElement.GetProperty("totalVehicles").GetInt32().Should().Be(1);
    }

    [PostgresFact]
    public async Task GetSummary_AsMechanic_ReturnsOnlyInInspectionAndCleaning()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Visible statuses: two in inspection, one being cleaned.
        var inspection = await SeedVehicleWithHistoryAsync(
            factory, mechanic,
            VehicleStatus.Available, VehicleStatus.InInspection, baseTime.AddHours(-1),
            make: "Honda", model: "Civic", year: 2021);
        await SeedVehicleAsync(factory, VehicleStatus.InInspection);
        var cleaning = await SeedVehicleWithHistoryAsync(
            factory, mechanic,
            VehicleStatus.InInspection, VehicleStatus.Cleaning, baseTime.AddHours(-2),
            make: "Toyota", model: "Corolla", year: 2020);

        // Hidden statuses, including the most recent history entry: it must not leak.
        await SeedVehicleAsync(factory, VehicleStatus.Available);
        await SeedVehicleAsync(factory, VehicleStatus.Available);
        await SeedVehicleAsync(factory, VehicleStatus.Available);
        await SeedVehicleAsync(factory, VehicleStatus.Reserved);
        await SeedVehicleWithHistoryAsync(
            factory, mechanic,
            VehicleStatus.Available, VehicleStatus.Sold, baseTime);
        await SeedVehicleAsync(factory, VehicleStatus.Sold);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard")
                .AsUser("clerk_mechanic", "mechanic@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        var byStatus = document.RootElement.GetProperty("vehiclesByStatus").EnumerateArray().ToList();

        // Only the visible statuses are returned; the other ones are not zero-filled.
        byStatus.Select(entry => entry.GetProperty("status").GetString())
            .Should().Equal(nameof(VehicleStatus.InInspection), nameof(VehicleStatus.Cleaning));
        CountOf(byStatus, nameof(VehicleStatus.InInspection)).Should().Be(2);
        CountOf(byStatus, nameof(VehicleStatus.Cleaning)).Should().Be(1);

        // The total covers only the vehicles the mechanic is allowed to see.
        document.RootElement.GetProperty("totalVehicles").GetInt32().Should().Be(3);

        var changes = document.RootElement.GetProperty("recentStatusChanges").EnumerateArray().ToList();
        changes.Should().HaveCount(2);
        changes.Select(change => change.GetProperty("newStatus").GetString())
            .Should().OnlyContain(statusName =>
                statusName == nameof(VehicleStatus.InInspection)
                || statusName == nameof(VehicleStatus.Cleaning));

        var newest = changes[0];
        newest.GetProperty("vehicleId").GetGuid().Should().Be(inspection.Id);
        newest.GetProperty("newStatus").GetString().Should().Be(nameof(VehicleStatus.InInspection));

        var oldest = changes[1];
        oldest.GetProperty("vehicleId").GetGuid().Should().Be(cleaning.Id);
        oldest.GetProperty("newStatus").GetString().Should().Be(nameof(VehicleStatus.Cleaning));
    }

    [PostgresFact]
    public async Task GetSummary_OnEmptyDatabase_ReturnsZeroedStatuses()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard")
                .AsUser("clerk_director", "director@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        var byStatus = document.RootElement.GetProperty("vehiclesByStatus").EnumerateArray().ToList();

        byStatus.Select(entry => entry.GetProperty("status").GetString())
            .Should().Equal(AllStatusNames);
        byStatus.Should().OnlyContain(entry => entry.GetProperty("count").GetInt32() == 0);
        document.RootElement.GetProperty("totalVehicles").GetInt32().Should().Be(0);
        document.RootElement.GetProperty("recentStatusChanges").GetArrayLength().Should().Be(0);
    }

    private static int CountOf(List<JsonElement> entries, string statusName) =>
        entries.Single(entry => entry.GetProperty("status").GetString() == statusName)
            .GetProperty("count").GetInt32();

    /// <summary>Inserts a vehicle without any status history.</summary>
    private static async Task<Vehicle> SeedVehicleAsync(PhineasApiFactory factory, VehicleStatus status)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var vehicle = new Vehicle
        {
            Make = "Toyota",
            Model = "Corolla",
            Year = 2020,
            Mileage = 1000,
            Status = status,
            QrCode = $"QR-{Guid.NewGuid():N}"
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        return vehicle;
    }

    /// <summary>Inserts a vehicle plus the status history row that led to its current status.</summary>
    private static async Task<Vehicle> SeedVehicleWithHistoryAsync(
        PhineasApiFactory factory,
        AppUser actor,
        VehicleStatus previousStatus,
        VehicleStatus newStatus,
        DateTime changedAt,
        string make = "Toyota",
        string model = "Corolla",
        int year = 2020)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var vehicle = new Vehicle
        {
            Make = make,
            Model = model,
            Year = year,
            Mileage = 1000,
            Status = newStatus,
            QrCode = $"QR-{Guid.NewGuid():N}"
        };
        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        dbContext.VehicleStatusHistory.Add(new VehicleStatusHistory
        {
            VehicleId = vehicle.Id,
            ChangedByUserId = actor.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedAt = changedAt
        });
        await dbContext.SaveChangesAsync();

        return vehicle;
    }
}
