using System.Net;
using System.Text.Json;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

/// <summary>
/// Acceptance tests for the user management endpoints. Every test starts from an
/// emptied database and re-seeds its own actors.
/// </summary>
[Collection("api")]
public sealed class UsersEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task ListUsers_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync("/api/v1/users");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task ListUsers_AsDirector_ReturnsEveryProfileWithItsRoles()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);
        var sales = await factory.SeedUserAsync(
            "clerk_sales", "sales@test.local", UserRoleNames.SalesAdvisor);
        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/users")
                .AsUser("clerk_director", "director@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        var profiles = document.RootElement.EnumerateArray().ToList();
        profiles.Should().HaveCount(3);

        var directorEntry = ProfileById(profiles, director.Id);
        directorEntry.GetProperty("email").GetString().Should().Be("director@test.local");
        directorEntry.GetProperty("displayName").GetString().Should().Be("director");
        directorEntry.GetProperty("isActive").GetBoolean().Should().BeTrue();
        RolesOf(directorEntry).Should().ContainSingle().Which.Should().Be(UserRoleNames.Director);

        RolesOf(ProfileById(profiles, sales.Id))
            .Should().ContainSingle().Which.Should().Be(UserRoleNames.SalesAdvisor);
        RolesOf(ProfileById(profiles, mechanic.Id))
            .Should().ContainSingle().Which.Should().Be(UserRoleNames.MechanicPreparer);
    }

    [PostgresFact]
    public async Task ListUsers_AsNonDirector_IsForbidden()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);
        await factory.SeedUserAsync("clerk_sales", "sales@test.local", UserRoleNames.SalesAdvisor);
        await factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var callers = new[]
        {
            (subject: "clerk_sales", email: "sales@test.local"),
            (subject: "clerk_mechanic", email: "mechanic@test.local")
        };

        foreach (var (subject, email) in callers)
        {
            var response = await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "/api/v1/users").AsUser(subject, email));

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }

    [PostgresFact]
    public async Task ListUsers_AsAuthenticatedUserWithoutProfile_IsForbidden()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/users")
                .AsUser("clerk_ghost", "ghost@test.local"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task AssignRole_AsDirector_GrantsRoleToUser_AndPersistsIt()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var target = await factory.SeedUserAsync("clerk_target", "target@test.local", null);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = UserRoleNames.MechanicPreparer }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        document.RootElement.GetProperty("id").GetGuid().Should().Be(target.Id);
        RolesOf(document.RootElement)
            .Should().ContainSingle().Which.Should().Be(UserRoleNames.MechanicPreparer);

        var listed = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/users")
                .AsUser("clerk_director", "director@test.local"));

        using var listDocument = await JsonResponse.ReadAsync(listed);
        var stored = listDocument.RootElement.EnumerateArray()
            .Single(profile => profile.GetProperty("id").GetGuid() == target.Id);
        RolesOf(stored).Should().ContainSingle().Which.Should().Be(UserRoleNames.MechanicPreparer);
    }

    [PostgresFact]
    public async Task AssignRole_AsDirector_ReplacesTheExistingRole()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var target = await factory.SeedUserAsync(
            "clerk_target", "target@test.local", UserRoleNames.SalesAdvisor);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = UserRoleNames.MechanicPreparer }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        RolesOf(document.RootElement)
            .Should().ContainSingle().Which.Should().Be(UserRoleNames.MechanicPreparer);
    }

    [PostgresFact]
    public async Task AssignRole_AsDirector_CanGrantTheDirectorRole()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var target = await factory.SeedUserAsync(
            "clerk_target", "target@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = UserRoleNames.Director }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);
        RolesOf(document.RootElement)
            .Should().ContainSingle().Which.Should().Be(UserRoleNames.Director);
    }

    [PostgresFact]
    public async Task AssignRole_AsNonDirector_IsForbidden()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);
        await factory.SeedUserAsync("clerk_sales", "sales@test.local", UserRoleNames.SalesAdvisor);
        var target = await factory.SeedUserAsync(
            "clerk_target", "target@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_sales", "sales@test.local")
                .WithJson(new { roleName = UserRoleNames.SalesAdvisor }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task AssignRole_UnknownUserId_IsNotFound()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{Guid.NewGuid()}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = UserRoleNames.MechanicPreparer }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task AssignRole_UnknownRole_IsBadRequest()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var target = await factory.SeedUserAsync("clerk_target", "target@test.local", null);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = "Plumber" }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task AssignRole_MissingRoleName_IsBadRequest()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var target = await factory.SeedUserAsync("clerk_target", "target@test.local", null);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{target.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task AssignRole_RemovingOwnDirectorRole_IsConflict()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/api/v1/users/{director.Id}/role")
                .AsUser("clerk_director", "director@test.local")
                .WithJson(new { roleName = UserRoleNames.SalesAdvisor }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static JsonElement ProfileById(List<JsonElement> profiles, Guid id) =>
        profiles.Single(profile => profile.GetProperty("id").GetGuid() == id);

    private static IEnumerable<string?> RolesOf(JsonElement profile) =>
        profile.GetProperty("roles").EnumerateArray().Select(role => role.GetString());
}
