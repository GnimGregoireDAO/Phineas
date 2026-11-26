using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class VehicleDescriptionEndpointsTests : IDisposable
{
    private const string Description = "Véhicule propre, un seul propriétaire.";

    private readonly PhineasApiFactory factory;
    private readonly FakeDescriptionTranslator translator = new();
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public VehicleDescriptionEndpointsTests(PhineasApiFactory factory)
    {
        this.factory = factory;
        app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IDescriptionTranslator>(translator)));
        client = app.CreateClient();
    }

    [PostgresFact]
    public async Task Description_IsTranslatedOnce_ThenServedFromTheCache()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var vehicleId = await SeedVehicleAsync();
        var url = $"/api/v1/vehicles/{vehicleId}/description?language=en";

        var first = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, url).AsUser(mechanic.ClerkUserId, mechanic.Email));
        var second = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, url).AsUser(mechanic.ClerkUserId, mechanic.Email));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await JsonResponse.ReadAsync(second)).RootElement;
        body.GetProperty("text").GetString().Should().Be($"[en] {Description}");
        body.GetProperty("status").GetString().Should().Be("Translated");
        translator.Calls.Should().ContainSingle();
    }

    [PostgresFact]
    public async Task Description_FallsBackToTheOriginal_WhenTranslationIsOff()
    {
        await factory.ResetDataAsync();
        translator.IsEnabled = false;
        var advisor = await factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"/api/v1/vehicles/{vehicleId}/description?language=es")
                .AsUser(advisor.ClerkUserId, advisor.Email));

        var body = (await JsonResponse.ReadAsync(response)).RootElement;
        body.GetProperty("text").GetString().Should().Be(Description);
        body.GetProperty("status").GetString().Should().Be("Unavailable");
    }

    [PostgresFact]
    public async Task Description_OfAnUnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var advisor = await factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"/api/v1/vehicles/{Guid.NewGuid()}/description?language=en")
                .AsUser(advisor.ClerkUserId, advisor.Email));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
    }

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var db = factory.CreateDbContext();
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 18500,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N"),
            Description = Description
        };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return vehicle.Id;
    }
}