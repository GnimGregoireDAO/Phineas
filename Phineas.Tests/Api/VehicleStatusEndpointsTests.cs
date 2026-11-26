using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class VehicleStatusEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task ChangeStatus_AsDirector_MovesInInspectionToCleaning()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.InInspection);

        var response = await client.SendAsync(StatusRequest(
            director,
            vehicle.Id,
            new { status = "Cleaning", note = "Preparation started" }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await JsonResponse.ReadAsync(response);
        updated.RootElement.GetProperty("id").GetGuid().Should().Be(vehicle.Id);
        updated.RootElement.GetProperty("status").GetString().Should().Be("Cleaning");

        var historyResponse = await SendAsync(
            director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}/status-history");
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = await JsonResponse.ReadAsync(historyResponse);
        history.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);

        var entry = history.RootElement.GetProperty("items")[0];
        entry.GetProperty("previousStatus").GetString().Should().Be("InInspection");
        entry.GetProperty("newStatus").GetString().Should().Be("Cleaning");
        entry.GetProperty("note").GetString().Should().Be("Preparation started");
        entry.GetProperty("changedByUserId").GetGuid().Should().Be(director.Id);
        entry.GetProperty("changedByName").GetString().Should().Be(director.DisplayName);
    }

    [PostgresFact]
    public async Task ChangeStatus_AsSalesAdvisor_MovesReservedToSold()
    {
        await factory.ResetDataAsync();
        var advisor = await factory.SeedUserAsync(
            "clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.Reserved);

        var response = await client.SendAsync(StatusRequest(
            advisor, vehicle.Id, new { status = "Sold" }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await JsonResponse.ReadAsync(response);
        updated.RootElement.GetProperty("status").GetString().Should().Be("Sold");
    }

    [PostgresFact]
    public async Task ChangeStatus_AsMechanicPreparer_MovesInInspectionToCleaning()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.InInspection);

        var response = await client.SendAsync(StatusRequest(
            mechanic, vehicle.Id, new { status = "Cleaning" }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await JsonResponse.ReadAsync(response);
        updated.RootElement.GetProperty("status").GetString().Should().Be("Cleaning");
    }

    [PostgresFact]
    public async Task ChangeStatus_AsMechanicPreparer_ToReserved_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.Available);

        var response = await client.SendAsync(StatusRequest(
            mechanic, vehicle.Id, new { status = "Reserved" }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task ChangeStatus_SameStatus_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.Cleaning);

        var response = await client.SendAsync(StatusRequest(
            director, vehicle.Id, new { status = "Cleaning" }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task ChangeStatus_FromSold_IsRejectedWith409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.Sold);

        var response = await client.SendAsync(StatusRequest(
            director, vehicle.Id, new { status = "Available" }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task ChangeStatus_WithUnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(StatusRequest(
            director, Guid.NewGuid(), new { status = "Cleaning" }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task ChangeStatus_WithNoteLongerThan500Characters_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.InInspection);

        var response = await client.SendAsync(StatusRequest(
            director, vehicle.Id, new { status = "Cleaning", note = new string('x', 501) }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task ChangeStatus_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();
        var vehicle = await SeedVehicleAsync();

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, $"/api/v1/vehicles/{vehicle.Id}/status")
                .WithJson(new { status = "Cleaning" }));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task History_IsOrderedNewestFirst()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.InInspection);

        (await client.SendAsync(StatusRequest(director, vehicle.Id, new { status = "Cleaning" })))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.SendAsync(StatusRequest(director, vehicle.Id, new { status = "Available" })))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var response = await SendAsync(
            director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}/status-history?pageSize=20");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = (await JsonResponse.ReadAsync(response)).RootElement.GetProperty("items");

        items.GetArrayLength().Should().Be(2);
        items[0].GetProperty("newStatus").GetString().Should().Be("Available");
        items[1].GetProperty("newStatus").GetString().Should().Be("Cleaning");
    }

    [PostgresFact]
    public async Task History_IsPaginated()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.InInspection);

        foreach (var status in new[] { "Cleaning", "Available", "Reserved" })
        {
            (await client.SendAsync(StatusRequest(director, vehicle.Id, new { status })))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var firstPage = await SendAsync(
            director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}/status-history?page=1&pageSize=2");
        firstPage.StatusCode.Should().Be(HttpStatusCode.OK);

        var first = await JsonResponse.ReadAsync(firstPage);
        first.RootElement.GetProperty("page").GetInt32().Should().Be(1);
        first.RootElement.GetProperty("pageSize").GetInt32().Should().Be(2);
        first.RootElement.GetProperty("totalCount").GetInt32().Should().Be(3);
        first.RootElement.GetProperty("items").GetArrayLength().Should().Be(2);

        var secondPage = await SendAsync(
            director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}/status-history?page=2&pageSize=2");
        secondPage.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await JsonResponse.ReadAsync(secondPage);
        second.RootElement.GetProperty("page").GetInt32().Should().Be(2);
        second.RootElement.GetProperty("items").GetArrayLength().Should().Be(1);
    }

    [PostgresFact]
    public async Task History_WithUnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await SendAsync(
            director, HttpMethod.Get, $"/api/v1/vehicles/{Guid.NewGuid()}/status-history");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task History_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();
        var vehicle = await SeedVehicleAsync();

        var response = await client.GetAsync($"/api/v1/vehicles/{vehicle.Id}/status-history");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<AppUser> SeedDirectorAsync() =>
        await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

    private static HttpRequestMessage StatusRequest(AppUser user, Guid vehicleId, object payload) =>
        new HttpRequestMessage(HttpMethod.Post, $"/api/v1/vehicles/{vehicleId}/status")
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName)
            .WithJson(payload);

    private Task<HttpResponseMessage> SendAsync(AppUser user, HttpMethod method, string url) =>
        client.SendAsync(new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName));

    private async Task<Vehicle> SeedVehicleAsync(
        string make = "Toyota",
        string model = "Corolla",
        int year = 2024,
        int mileage = 1_000,
        VehicleStatus status = VehicleStatus.InInspection,
        string? vin = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IVehicleRepository>();

        var vehicle = new Vehicle
        {
            Make = make,
            Model = model,
            Year = year,
            Mileage = mileage,
            Status = status,
            QrCode = Guid.NewGuid().ToString("N"),
            Vin = vin
        };

        await repository.AddAsync(vehicle, CancellationToken.None);

        return vehicle;
    }
}
