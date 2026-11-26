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
public sealed class VehiclesEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    private const string KnownVin = "1HGCM82633A004352";

    [PostgresFact]
    public async Task Create_AsDirector_Returns201WithVehicleInInspection()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(CreateVehicleRequest(
            director,
            new
            {
                make = "Toyota",
                model = "Corolla",
                year = 2024,
                mileage = 12_500,
                vin = KnownVin,
                color = "Black",
                description = "Company car"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var vehicle = await JsonResponse.ReadAsync(response);
        vehicle.RootElement.GetProperty("id").GetGuid().Should().NotBeEmpty();
        vehicle.RootElement.GetProperty("make").GetString().Should().Be("Toyota");
        vehicle.RootElement.GetProperty("model").GetString().Should().Be("Corolla");
        vehicle.RootElement.GetProperty("year").GetInt32().Should().Be(2024);
        vehicle.RootElement.GetProperty("mileage").GetInt32().Should().Be(12_500);
        vehicle.RootElement.GetProperty("vin").GetString().Should().Be(KnownVin);
        vehicle.RootElement.GetProperty("color").GetString().Should().Be("Black");
        vehicle.RootElement.GetProperty("description").GetString().Should().Be("Company car");
        vehicle.RootElement.GetProperty("status").GetString().Should().Be("InInspection");
        vehicle.RootElement.GetProperty("qrCode").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [PostgresFact]
    public async Task Create_AsSalesAdvisor_Returns201()
    {
        await factory.ResetDataAsync();
        var advisor = await factory.SeedUserAsync(
            "clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);

        var response = await client.SendAsync(CreateVehicleRequest(
            advisor,
            new { make = "Renault", model = "Clio", year = 2023, mileage = 20_000 }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var vehicle = await JsonResponse.ReadAsync(response);
        vehicle.RootElement.GetProperty("make").GetString().Should().Be("Renault");
        vehicle.RootElement.GetProperty("status").GetString().Should().Be("InInspection");
    }

    [PostgresFact]
    public async Task Create_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(CreateVehicleRequest(
            mechanic,
            new { make = "Peugeot", model = "208", year = 2022, mileage = 5_000 }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Create_WithYearBefore1886_Returns400()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(CreateVehicleRequest(
            director,
            new { make = "Ford", model = "Model T", year = 1885, mileage = 0 }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Create_WithNegativeMileage_Returns400()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(CreateVehicleRequest(
            director,
            new { make = "Ford", model = "Model T", year = 1920, mileage = -10 }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Create_WithoutMake_Returns400()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(CreateVehicleRequest(
            director,
            new { model = "Corolla", year = 2024, mileage = 1_000 }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Create_WithAlreadyUsedVin_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var first = await client.SendAsync(CreateVehicleRequest(
            director,
            new { make = "Toyota", model = "Corolla", year = 2024, mileage = 1_000, vin = KnownVin }));
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await client.SendAsync(CreateVehicleRequest(
            director,
            new { make = "Honda", model = "Civic", year = 2023, mileage = 2_000, vin = KnownVin }));

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Search_AsDirector_ReturnsPagedResults()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await SeedVehicleAsync(make: "Toyota", model: "Corolla", status: VehicleStatus.Available);
        await SeedVehicleAsync(make: "Toyota", model: "Camry", status: VehicleStatus.Sold);
        await SeedVehicleAsync(make: "Honda", model: "Civic", status: VehicleStatus.Available);

        var response = await SendAsync(director, HttpMethod.Get, "/api/v1/vehicles?page=1&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await JsonResponse.ReadAsync(response);
        page.RootElement.GetProperty("page").GetInt32().Should().Be(1);
        page.RootElement.GetProperty("pageSize").GetInt32().Should().Be(2);
        page.RootElement.GetProperty("totalCount").GetInt32().Should().Be(3);
        page.RootElement.GetProperty("items").GetArrayLength().Should().Be(2);
    }

    [PostgresFact]
    public async Task Search_FiltersByStatusAndSearchText()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await SeedVehicleAsync(make: "Toyota", model: "Corolla", status: VehicleStatus.Available);
        await SeedVehicleAsync(make: "Toyota", model: "Camry", status: VehicleStatus.Sold);
        await SeedVehicleAsync(make: "Honda", model: "Civic", status: VehicleStatus.Available);

        var response = await SendAsync(
            director,
            HttpMethod.Get,
            "/api/v1/vehicles?search=Toyota&status=Available&sortBy=model&descending=true");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await JsonResponse.ReadAsync(response);
        page.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);

        var item = page.RootElement.GetProperty("items")[0];
        item.GetProperty("make").GetString().Should().Be("Toyota");
        item.GetProperty("model").GetString().Should().Be("Corolla");
        item.GetProperty("status").GetString().Should().Be("Available");
    }

    [PostgresFact]
    public async Task Search_SortsByYearDescending()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await SeedVehicleAsync(make: "Toyota", model: "Yaris", year: 2020);
        await SeedVehicleAsync(make: "Toyota", model: "Corolla", year: 2024);
        await SeedVehicleAsync(make: "Toyota", model: "Camry", year: 2022);

        var response = await SendAsync(
            director, HttpMethod.Get, "/api/v1/vehicles?sortBy=year&descending=true");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = (await JsonResponse.ReadAsync(response)).RootElement.GetProperty("items");

        items.EnumerateArray().Select(item => item.GetProperty("model").GetString())
            .Should().Equal("Corolla", "Camry", "Yaris");
    }

    [PostgresFact]
    public async Task Search_MatchesDescriptionAndFoldsAccents()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await SeedVehicleAsync(
            make: "Honda",
            model: "Civic",
            description: "témoin moteur allumé");
        await SeedVehicleAsync(
            make: "Toyota",
            model: "Corolla",
            description: "rien à signaler");

        // « temoin » sans accent doit trouver « témoin » : le critère d'acceptation
        // de l'issue porte sur la recherche insensible aux accents.
        var response = await SendAsync(
            director, HttpMethod.Get, "/api/v1/vehicles?search=temoin");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await JsonResponse.ReadAsync(response);
        page.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
        page.RootElement.GetProperty("items")[0].GetProperty("model").GetString()
            .Should().Be("Civic");
    }

    [PostgresFact]
    public async Task Search_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync("/api/v1/vehicles");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Search_UnknownUserWithoutRole_IsForbidden()
    {
        await factory.ResetDataAsync();

        // The identity is authenticated but has no local profile, hence no role claim.
        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/vehicles")
                .AsUser("clerk_unknown", "unknown@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Get_KnownVehicle_ReturnsIt()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(
            make: "Renault", model: "Clio", year: 2021, mileage: 3_000,
            status: VehicleStatus.Available, vin: KnownVin);

        var response = await SendAsync(director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await JsonResponse.ReadAsync(response);
        body.RootElement.GetProperty("id").GetGuid().Should().Be(vehicle.Id);
        body.RootElement.GetProperty("make").GetString().Should().Be("Renault");
        body.RootElement.GetProperty("model").GetString().Should().Be("Clio");
        body.RootElement.GetProperty("year").GetInt32().Should().Be(2021);
        body.RootElement.GetProperty("mileage").GetInt32().Should().Be(3_000);
        body.RootElement.GetProperty("status").GetString().Should().Be("Available");
        body.RootElement.GetProperty("qrCode").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [PostgresFact]
    public async Task Get_UnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await SendAsync(director, HttpMethod.Get, $"/api/v1/vehicles/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Delete_AsDirector_WithoutDependencies_Returns204()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync(status: VehicleStatus.Available);

        var response = await SendAsync(director, HttpMethod.Delete, $"/api/v1/vehicles/{vehicle.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var fetch = await SendAsync(director, HttpMethod.Get, $"/api/v1/vehicles/{vehicle.Id}");
        fetch.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Delete_AsSalesAdvisor_IsForbidden()
    {
        await factory.ResetDataAsync();
        var advisor = await factory.SeedUserAsync(
            "clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        var vehicle = await SeedVehicleAsync();

        var response = await SendAsync(advisor, HttpMethod.Delete, $"/api/v1/vehicles/{vehicle.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Delete_WithStatusHistory_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();

        await using (var dbContext = factory.CreateDbContext())
        {
            dbContext.VehicleStatusHistory.Add(new VehicleStatusHistory
            {
                VehicleId = vehicle.Id,
                ChangedByUserId = director.Id,
                PreviousStatus = VehicleStatus.InInspection,
                NewStatus = VehicleStatus.Cleaning,
                ChangedAt = DateTime.UtcNow,
                Note = "Seeded history"
            });

            await dbContext.SaveChangesAsync();
        }

        var response = await SendAsync(director, HttpMethod.Delete, $"/api/v1/vehicles/{vehicle.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Delete_UnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await SendAsync(director, HttpMethod.Delete, $"/api/v1/vehicles/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<AppUser> SeedDirectorAsync() =>
        await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

    private static HttpRequestMessage CreateVehicleRequest(AppUser user, object payload) =>
        new HttpRequestMessage(HttpMethod.Post, "/api/v1/vehicles")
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
        string? vin = null,
        string? description = null)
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
            Vin = vin,
            Description = description
        };

        await repository.AddAsync(vehicle, CancellationToken.None);

        return vehicle;
    }
}
