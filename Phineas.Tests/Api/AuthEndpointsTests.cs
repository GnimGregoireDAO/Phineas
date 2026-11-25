using System.Net;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class AuthEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task GetProfile_WithoutIdentity_IsUnauthorized()
    {
        var response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Synchronize_CreatesProfileWithNoRole_AndThenReturnsIt()
    {
        await factory.ResetDataAsync();
        // The very first profile of an empty database becomes Director: seed one so
        // this test observes the "no role" path.
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);

        var created = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/me")
                .AsUser("clerk_new_user", "new.user@test.local", "New User"));

        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var profile = await JsonResponse.ReadAsync(created);
        profile.RootElement.GetProperty("email").GetString().Should().Be("new.user@test.local");
        profile.RootElement.GetProperty("roles").GetArrayLength().Should().Be(0);

        var fetched = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me")
                .AsUser("clerk_new_user", "new.user@test.local"));

        fetched.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [PostgresFact]
    public async Task Synchronize_BootstrapEmail_BecomesDirector()
    {
        await factory.ResetDataAsync();

        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/me")
                .AsUser("clerk_director", "director@test.local", "Boot Director"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var profile = await JsonResponse.ReadAsync(response);
        profile.RootElement.GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString())
            .Should().ContainSingle("Director");
    }

    [PostgresFact]
    public async Task Synchronize_IgnoresAccountTypeFromTheBody()
    {
        await factory.ResetDataAsync();
        await factory.SeedUserAsync("clerk_bootstrap", "director@test.local", UserRoleNames.Director);

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/auth/me")
            .AsUser("clerk_sneaky", "sneaky@test.local", "Sneaky")
            .WithJson(new { accountType = "Director" });

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var profile = await JsonResponse.ReadAsync(response);
        profile.RootElement.GetProperty("roles").GetArrayLength().Should().Be(0);
    }
}
