using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Listings.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class ListingsEndpointsTests : IDisposable
{
    private const string GenerateUrl = "/api/v1/listings/generate";
    private const string Vin = "2HGFE2F59NH512347";

    private readonly PhineasApiFactory factory;
    private readonly FakeListingGenerator generator = new();
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public ListingsEndpointsTests(PhineasApiFactory factory)
    {
        this.factory = factory;
        app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IListingGenerator>(generator)));
        client = app.CreateClient();
    }

    [PostgresFact]
    public async Task Generate_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(GenerateRequest(mechanic, new { vehicleId }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        generator.LastPrompt.Should().BeNull();
    }

    [PostgresFact]
    public async Task Generate_AsSalesAdvisor_ReturnsDraftWithoutSendingVin()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(GenerateRequest(advisor, new { vehicleId, language = "en" }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var draft = await JsonResponse.ReadAsync(response);
        draft.RootElement.GetProperty("title").GetString().Should().Be("2022 Honda Civic");
        draft.RootElement.GetProperty("language").GetString().Should().Be("en");
        draft.RootElement.GetProperty("requiresHumanReview").GetBoolean().Should().BeTrue();
        generator.LastPrompt!.ToString().Should().NotContain(Vin);
    }

    [PostgresFact]
    public async Task Generate_UnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();

        var response = await client.SendAsync(GenerateRequest(advisor, new { vehicleId = Guid.NewGuid() }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Generate_UnsupportedLanguage_Returns400()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(GenerateRequest(advisor, new { vehicleId, language = "de" }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Generate_ProviderUnavailable_Returns503()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        var vehicleId = await SeedVehicleAsync();
        generator.Failure = new ListingProviderUnavailableException();

        var response = await client.SendAsync(GenerateRequest(advisor, new { vehicleId }));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
    }

    private static HttpRequestMessage GenerateRequest(AppUser user, object body) =>
        new HttpRequestMessage(HttpMethod.Post, GenerateUrl).AsUser(user.ClerkUserId, user.Email).WithJson(body);

    private Task<AppUser> SeedAdvisorAsync() =>
        factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var db = factory.CreateDbContext();
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 18500,
            Vin = Vin,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N")
        };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return vehicle.Id;
    }
}