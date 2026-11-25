using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class VehicleDefectsEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task Create_AsMechanicPreparer_Returns201()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic",
            "mechanic@test.local",
            UserRoleNames.MechanicPreparer);
        var vehicle = await SeedVehicleAsync();

        var response = await SendAsync(
            mechanic,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects",
            new
            {
                category = DefectCategory.Brakes,
                severity = DefectSeverity.Critical,
                note = "grincement frein avant"
            });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var defect = await JsonResponse.ReadAsync(response);
        defect.RootElement.GetProperty("category").GetString().Should().Be("Brakes");
        defect.RootElement.GetProperty("severity").GetString().Should().Be("Critical");
        defect.RootElement.GetProperty("reportedById").GetGuid().Should().Be(mechanic.Id);
        defect.RootElement.GetProperty("resolvedAt").ValueKind
            .Should().Be(System.Text.Json.JsonValueKind.Null);
        defect.RootElement.GetProperty("isActive").GetBoolean().Should().BeTrue();
    }

    [Theory]
    [InlineData(UserRoleNames.Director)]
    [InlineData(UserRoleNames.SalesAdvisor)]
    [InlineData(UserRoleNames.MechanicPreparer)]
    public async Task Create_ForEveryVehicleRole_IsAllowed(string roleName)
    {
        // RBAC criterion: the three roles that work on vehicles may report a defect.
        await factory.ResetDataAsync();
        var user = await factory.SeedUserAsync($"clerk_{roleName.ToLowerInvariant()}", $"{roleName}@test.local", roleName);
        var vehicle = await SeedVehicleAsync();

        var response = await SendAsync(
            user,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects",
            new { category = DefectCategory.Engine, severity = DefectSeverity.Minor });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [PostgresFact]
    public async Task Search_UnknownUserWithoutRole_IsForbidden()
    {
        await factory.ResetDataAsync();
        var vehicle = await SeedVehicleAsync();

        var response = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/vehicles/{vehicle.Id}/defects")
            .AsUser("clerk_unknown", "unknown@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Search_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();
        var vehicle = await SeedVehicleAsync();

        var response = await client.GetAsync($"/api/v1/vehicles/{vehicle.Id}/defects");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Search_FiltersByCategoryAndSeverity()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();

        await CreateDefectAsync(director, vehicle.Id, DefectCategory.Brakes, DefectSeverity.Critical);
        await CreateDefectAsync(director, vehicle.Id, DefectCategory.Brakes, DefectSeverity.Minor);
        await CreateDefectAsync(director, vehicle.Id, DefectCategory.Engine, DefectSeverity.Critical);

        var filtered = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/vehicles/{vehicle.Id}/defects?category=Brakes&severity=Critical")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));

        filtered.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await JsonResponse.ReadAsync(filtered);
        page.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    [PostgresFact]
    public async Task Resolve_RecordsActorAndDate_ThenLeavesHistoryReadable()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_resolver",
            "resolver@test.local",
            UserRoleNames.MechanicPreparer);
        var vehicle = await SeedVehicleAsync();
        var created = await CreateDefectAsync(
            director,
            vehicle.Id,
            DefectCategory.Tires,
            DefectSeverity.Major,
            "pneu à remplacer");

        var defectId = created.RootElement.GetProperty("id").GetGuid();

        var resolveResponse = await SendAsync(
            mechanic,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{defectId}/resolve");

        resolveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var resolved = await JsonResponse.ReadAsync(resolveResponse);
        resolved.RootElement.GetProperty("resolvedById").GetGuid().Should().Be(mechanic.Id);
        resolved.RootElement.GetProperty("resolvedByName").GetString().Should().NotBeNullOrEmpty();
        resolved.RootElement.GetProperty("resolvedAt").ValueKind
            .Should().Be(System.Text.Json.JsonValueKind.String);
        resolved.RootElement.GetProperty("note").GetString().Should().Be("pneu à remplacer");

        var historyResponse = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/vehicles/{vehicle.Id}/defects?status=All")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));
        var history = await JsonResponse.ReadAsync(historyResponse);
        history.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);

        var activeOnlyResponse = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/vehicles/{vehicle.Id}/defects?status=Active")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));
        var activeOnly = await JsonResponse.ReadAsync(activeOnlyResponse);
        activeOnly.RootElement.GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [PostgresFact]
    public async Task Resolve_Twice_Conflicts()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var created = await CreateDefectAsync(
            director,
            vehicle.Id,
            DefectCategory.Body,
            DefectSeverity.Minor);
        var defectId = created.RootElement.GetProperty("id").GetGuid();

        var first = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{defectId}/resolve");
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{defectId}/resolve");

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Update_ResolvedDefect_Conflicts()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var created = await CreateDefectAsync(
            director,
            vehicle.Id,
            DefectCategory.Body,
            DefectSeverity.Minor);
        var defectId = created.RootElement.GetProperty("id").GetGuid();

        var resolve = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{defectId}/resolve");
        resolve.StatusCode.Should().Be(HttpStatusCode.OK);

        var update = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{defectId}",
            new { category = DefectCategory.Safety, severity = DefectSeverity.Critical });

        update.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task GetVehicleDetail_IncludesActiveDefectsOnly()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var created = await CreateDefectAsync(
            director,
            vehicle.Id,
            DefectCategory.Brakes,
            DefectSeverity.Critical);
        var defectId = created.RootElement.GetProperty("id").GetGuid();

        var resolved = await CreateDefectAsync(
            director,
            vehicle.Id,
            DefectCategory.Electrical,
            DefectSeverity.Minor);
        var resolvedId = resolved.RootElement.GetProperty("id").GetGuid();
        var resolve = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicle.Id}/defects/{resolvedId}/resolve");
        resolve.StatusCode.Should().Be(HttpStatusCode.OK);

        var detailResponse = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/v1/vehicles/{vehicle.Id}")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));

        detailResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var detail = await JsonResponse.ReadAsync(detailResponse);
        var active = detail.RootElement.GetProperty("activeDefects");
        active.GetArrayLength().Should().Be(1);
        active[0].GetProperty("id").GetGuid().Should().Be(defectId);
    }

    [PostgresFact]
    public async Task Search_VehiclesByDefectFilters_CombinesWithFreeText()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var withBrakes = await SeedVehicleAsync(make: "Honda", model: "Civic");
        var other = await SeedVehicleAsync(make: "Toyota", model: "Corolla");

        await CreateDefectAsync(
            director,
            withBrakes.Id,
            DefectCategory.Brakes,
            DefectSeverity.Critical);
        await CreateDefectAsync(
            director,
            other.Id,
            DefectCategory.Engine,
            DefectSeverity.Minor);

        // « civic » alone would match one vehicle; Brakes + Critical narrows it to
        // the same one, and Engine excludes it. The axes combine (logical AND).
        var matching = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/vehicles?search=civic&defectCategory=Brakes&defectSeverity=Critical")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));

        var matchingPage = await JsonResponse.ReadAsync(matching);
        matchingPage.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);

        var conflicting = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/vehicles?search=civic&defectCategory=Engine")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));

        var conflictingPage = await JsonResponse.ReadAsync(conflicting);
        conflictingPage.RootElement.GetProperty("totalCount").GetInt32().Should().Be(0);

        var resolvedIgnored = await CreateDefectAsync(
            director,
            other.Id,
            DefectCategory.Brakes,
            DefectSeverity.Critical);
        var resolvedId = resolvedIgnored.RootElement.GetProperty("id").GetGuid();
        var resolve = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{other.Id}/defects/{resolvedId}/resolve");
        resolve.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterResolve = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Get,
            "/api/v1/vehicles?defectCategory=Brakes&defectSeverity=Critical")
            .AsUser(director.ClerkUserId, director.Email, director.DisplayName));

        var afterResolvePage = await JsonResponse.ReadAsync(afterResolve);
        afterResolvePage.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    [PostgresFact]
    public async Task Create_UnknownVehicle_IsNotFound()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await SendAsync(
            director,
            HttpMethod.Post,
            $"/api/v1/vehicles/{Guid.NewGuid()}/defects",
            new { category = DefectCategory.Other, severity = DefectSeverity.Minor });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<AppUser> SeedDirectorAsync() =>
        await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

    private async Task<JsonDocument> CreateDefectAsync(
        AppUser actor,
        Guid vehicleId,
        DefectCategory category,
        DefectSeverity severity,
        string? note = null)
    {
        var response = await SendAsync(
            actor,
            HttpMethod.Post,
            $"/api/v1/vehicles/{vehicleId}/defects",
            new { category, severity, note });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        return await JsonResponse.ReadAsync(response);
    }

    private async Task<Vehicle> SeedVehicleAsync(
        string make = "Toyota",
        string model = "Corolla")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IVehicleRepository>();

        var vehicle = new Vehicle
        {
            Make = make,
            Model = model,
            Year = 2024,
            Mileage = 1_000,
            Status = VehicleStatus.InInspection,
            QrCode = Guid.NewGuid().ToString("N")
        };

        await repository.AddAsync(vehicle, CancellationToken.None);

        return vehicle;
    }

    private Task<HttpResponseMessage> SendAsync(
        AppUser user,
        HttpMethod method,
        string url,
        object? payload = null)
    {
        var request = new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName);

        if (payload is not null)
        {
            request = request.WithJson(payload);
        }

        return client.SendAsync(request);
    }
}
