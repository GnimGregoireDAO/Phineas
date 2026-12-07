using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class MessagingUsersEndpointsTests(
    PhineasApiFactory factory)
{
    private const string UsersUrl =
        "/api/v1/messaging/users";

    private readonly HttpClient client =
        factory.CreateClient();

    private static HttpRequestMessage Request(
        string url,
        AppUser user) =>
        new HttpRequestMessage(HttpMethod.Get, url)
            .AsUser(user.ClerkUserId, user.Email);

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync(
            "clerk_director",
            "director@test.local",
            UserRoleNames.Director);

    private async Task<AppUser> SeedInactiveUserAsync()
    {
        var user = await factory.SeedUserAsync(
            "clerk_inactive",
            "inactive@test.local",
            UserRoleNames.SalesAdvisor);

        await using var db = factory.CreateDbContext();

        var storedUser = await db.AppUsers
            .SingleAsync(u => u.Id == user.Id);

        storedUser.IsActive = false;

        await db.SaveChangesAsync();

        return user;
    }

    [PostgresFact]
    public async Task List_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync(UsersUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task List_WithoutRole_IsForbidden()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await factory.SeedUserAsync(
            "clerk_no_role",
            "norole@test.local",
            null);

        var response = await client.SendAsync(
            Request(UsersUrl, user));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task List_InactiveUser_IsForbidden()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await SeedInactiveUserAsync();

        var response = await client.SendAsync(
            Request(UsersUrl, user));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task List_ReturnsEligibleUsers()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var advisor = await factory.SeedUserAsync(
            "clerk_advisor",
            "advisor@test.local",
            UserRoleNames.SalesAdvisor);

        var mechanic = await factory.SeedUserAsync(
            "clerk_mechanic",
            "mechanic@test.local",
            UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(
            Request(UsersUrl, currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var ids = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();

        ids.Should().BeEquivalentTo(
            new[] { advisor.Id, mechanic.Id });
    }

    [PostgresFact]
    public async Task List_ExcludesCurrentUser()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var response = await client.SendAsync(
            Request(UsersUrl, currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        document.RootElement
            .GetProperty("items")
            .GetArrayLength()
            .Should().Be(0);
    }

    [PostgresFact]
    public async Task List_ExcludesInactiveUsers()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var inactiveUser =
            await SeedInactiveUserAsync();

        var response = await client.SendAsync(
            Request(UsersUrl, currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var ids = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();

        ids.Should().NotContain(inactiveUser.Id);
    }

    [PostgresFact]
    public async Task List_ExcludesUsersWithoutRole()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var noRoleUser = await factory.SeedUserAsync(
            "clerk_no_role",
            "norole@test.local",
            null);

        var response = await client.SendAsync(
            Request(UsersUrl, currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var ids = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();

        ids.Should().NotContain(noRoleUser.Id);
    }

    [PostgresFact]
    public async Task List_SearchFiltersByDisplayName()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        await factory.SeedUserAsync(
            "clerk_alex",
            "alex@test.local",
            UserRoleNames.SalesAdvisor);

        await factory.SeedUserAsync(
            "clerk_alexandre",
            "alexandre@test.local",
            UserRoleNames.MechanicPreparer);

        await factory.SeedUserAsync(
            "clerk_marie",
            "marie@test.local",
            UserRoleNames.SalesAdvisor);

        var response = await client.SendAsync(
            Request(
                $"{UsersUrl}?search=ALEx",
                currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var names = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(item =>
                item.GetProperty("displayName").GetString())
            .ToArray();

        names.Should().Equal("alex", "alexandre");

        document.RootElement
            .GetProperty("totalCount")
            .GetInt32()
            .Should().Be(2);
    }

    [PostgresFact]
    public async Task List_ReturnsPaginatedResults()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        foreach (var name in new[] { "alex", "marie", "patrick" })
        {
            await factory.SeedUserAsync(
                $"clerk_{name}",
                $"{name}@test.local",
                UserRoleNames.SalesAdvisor);
        }

        var response = await client.SendAsync(
            Request(
                $"{UsersUrl}?page=2&pageSize=2",
                currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var root = document.RootElement;

        root.GetProperty("page")
            .GetInt32().Should().Be(2);

        root.GetProperty("pageSize")
            .GetInt32().Should().Be(2);

        root.GetProperty("totalCount")
            .GetInt32()
            .Should().Be(3);

        var items = root.GetProperty("items");

        items.GetArrayLength().Should().Be(1);

        items[0].GetProperty("displayName")
            .GetString().Should().Be("patrick");
    }

    [PostgresFact]
    public async Task List_InvalidPage_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var response = await client.SendAsync(
            Request(
                $"{UsersUrl}?page=0",
                currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task List_InvalidPageSize_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        var response = await client.SendAsync(
            Request(
                $"{UsersUrl}?pageSize=101",
                currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task List_DoesNotExposePrivateUserData()
    {
        await factory.ResetDataAsync();

        var currentUser = await SeedDirectorAsync();

        await factory.SeedUserAsync(
            "clerk_recipient",
            "recipient@test.local",
            UserRoleNames.SalesAdvisor);

        var response = await client.SendAsync(
            Request(UsersUrl, currentUser));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var items = document.RootElement
            .GetProperty("items");

        items.GetArrayLength().Should().Be(1);

        var properties = items[0]
            .EnumerateObject()
            .Select(property => property.Name)
            .ToArray();

        properties.Should().BeEquivalentTo(
            new[] { "id", "displayName" });
    }
}
