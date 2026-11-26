using System.Net;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class VehicleReferenceEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task CreateVehicle_WithCasedDuplicate_StoresCanonicalLabel()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        // The reference data does not exist yet: it is created on first use.
        var response = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/vehicles",
            new { make = "honda", model = "civic", year = 2024, mileage = 1000 });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var vehicle = await JsonResponse.ReadAsync(response);
        vehicle.RootElement.GetProperty("make").GetString().Should().Be("Honda");
        vehicle.RootElement.GetProperty("model").GetString().Should().Be("Civic");

        // A second vehicle typed « HONDA » resolves onto the same entry: no duplicate.
        var second = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/vehicles",
            new { make = "HONDA", model = "CIVIC", year = 2023, mileage = 2000 });

        second.StatusCode.Should().Be(HttpStatusCode.Created);

        var makes = await GetJsonAsync("/api/v1/reference/makes?pageSize=50", director);
        makes.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    [PostgresFact]
    public async Task CreateMake_DuplicateCasing_Conflicts()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var first = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/reference/makes",
            new { name = "Hyundai" });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        // Acceptance criterion: cannot create « HYUNDAI » when « Hyundai » exists.
        var duplicate = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/reference/makes",
            new { name = "HYUNDAI" });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var body = await JsonResponse.ReadAsync(duplicate);
        body.RootElement.GetProperty("code").GetString().Should().Be("reference.duplicate");
    }

    [Theory]
    [InlineData(UserRoleNames.Director)]
    [InlineData(UserRoleNames.SalesAdvisor)]
    public async Task Management_AllowedForDirectorAndSalesAdvisor(string roleName)
    {
        await factory.ResetDataAsync();
        var user = await factory.SeedUserAsync(
            $"clerk_{roleName.ToLowerInvariant()}", $"{roleName}@test.local", roleName);

        var response = await SendAsync(
            user,
            HttpMethod.Post,
            "/api/v1/reference/makes",
            new { name = "Kia" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [PostgresFact]
    public async Task Management_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var response = await SendAsync(
            mechanic,
            HttpMethod.Post,
            "/api/v1/reference/makes",
            new { name = "Kia" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Read_MakesAndModels_FeedsTheCascadingDropdowns()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        await SendAsync(director, HttpMethod.Post, "/api/v1/reference/makes", new { name = "Mazda" });
        var modelsResponse = await SendAsync(
            director, HttpMethod.Post, "/api/v1/reference/models", new { makeId = Guid.Empty, name = "Mazda3" });
        modelsResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Resolve the real make id through the read endpoint, then attach a model.
        var makes = await GetJsonAsync("/api/v1/reference/makes", director);
        var makeId = makes.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();

        var modelResponse = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/reference/models",
            new { makeId, name = "Mazda3" });
        modelResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var models = await GetJsonAsync($"/api/v1/reference/models?makeId={makeId}", director);
        models.RootElement.GetArrayLength().Should().Be(1);
        models.RootElement[0].GetProperty("name").GetString().Should().Be("Mazda3");
        models.RootElement[0].GetProperty("makeName").GetString().Should().Be("Mazda");
    }

    [PostgresFact]
    public async Task Merge_ReassignsVehiclesAndDeactivatesTheSource()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var source = await SendAsync(
            director, HttpMethod.Post, "/api/v1/reference/makes", new { name = "honda" });
        source.StatusCode.Should().Be(HttpStatusCode.Created);
        var target = await SendAsync(
            director, HttpMethod.Post, "/api/v1/reference/makes", new { name = "Honda Motor" });
        target.StatusCode.Should().Be(HttpStatusCode.Created);

        var sourceId = (await JsonResponse.ReadAsync(source)).RootElement.GetProperty("id").GetGuid();
        var targetId = (await JsonResponse.ReadAsync(target)).RootElement.GetProperty("id").GetGuid();

        var vehicle = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/vehicles",
            new { make = "honda", model = "civic", year = 2022, mileage = 500 });
        vehicle.StatusCode.Should().Be(HttpStatusCode.Created);
        var vehicleId = (await JsonResponse.ReadAsync(vehicle)).RootElement.GetProperty("id").GetGuid();

        var merge = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/reference/merge",
            new { kind = 0, sourceId, targetId });
        merge.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var makes = await GetJsonAsync("/api/v1/reference/makes", director);
        makes.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
        makes.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid().Should().Be(targetId);
        makes.RootElement.GetProperty("items")[0].GetProperty("usedCount").GetInt32().Should().Be(1);

        var all = await GetJsonAsync("/api/v1/reference/makes?includeInactive=true", director);
        all.RootElement.GetProperty("totalCount").GetInt32().Should().Be(2);

        var detail = await GetJsonAsync($"/api/v1/vehicles/{vehicleId}", director);
        detail.RootElement.GetProperty("makeId").GetGuid().Should().Be(targetId);
    }

    [PostgresFact]
    public async Task Merge_SourceAndTargetIdentical_IsBadRequest()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var same = Guid.NewGuid();

        var response = await SendAsync(
            director,
            HttpMethod.Post,
            "/api/v1/reference/merge",
            new { kind = 0, sourceId = same, targetId = same });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Reference_ReadWithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync("/api/v1/reference/makes");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<AppUser> SeedDirectorAsync() =>
        await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

    private async Task<HttpResponseMessage> SendAsync(
        AppUser user,
        HttpMethod method,
        string url,
        object payload)
    {
        var request = new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName)
            .WithJson(payload);

        return await client.SendAsync(request);
    }

    private async Task<System.Text.Json.JsonDocument> GetJsonAsync(string url, AppUser user)
    {
        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return await JsonResponse.ReadAsync(response);
    }
}
