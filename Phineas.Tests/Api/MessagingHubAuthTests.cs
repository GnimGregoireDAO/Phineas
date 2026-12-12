using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class MessagingHubAuthTests(
    PhineasApiFactory factory)
{
    private const string NegotiateUrl =
        "/hubs/messaging/negotiate?negotiateVersion=1";

    private readonly HttpClient client =
        factory.CreateClient();

    private async Task<HttpResponseMessage> NegotiateAsync(
        AppUser? user = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            NegotiateUrl);

        request.Content = new StringContent(
            "{}",
            Encoding.UTF8,
            "application/json");

        if (user is not null)
        {
            request.AsUser(
                user.ClerkUserId,
                user.Email);
        }

        return await client.SendAsync(request);
    }

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync(
            "clerk_director",
            "director@test.local",
            UserRoleNames.Director);

    [PostgresFact]
    public async Task Negotiate_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await NegotiateAsync();

        response.StatusCode.Should()
            .Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Negotiate_WithoutRole_IsForbidden()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await factory.SeedUserAsync(
            "clerk_no_role",
            "norole@test.local",
            null);

        var response = await NegotiateAsync(user);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Negotiate_InactiveUser_IsForbidden()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await factory.SeedUserAsync(
            "clerk_inactive",
            "inactive@test.local",
            UserRoleNames.SalesAdvisor);

        await using (var db = factory.CreateDbContext())
        {
            var storedUser = await db.AppUsers
                .SingleAsync(u => u.Id == user.Id);

            storedUser.IsActive = false;

            await db.SaveChangesAsync();
        }

        var response = await NegotiateAsync(user);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Negotiate_UnknownUser_IsForbidden()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var unknownUser = new AppUser
        {
            ClerkUserId = "clerk_unknown",
            Email = "unknown@test.local",
            DisplayName = "Unknown"
        };

        var response = await NegotiateAsync(unknownUser);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Negotiate_Director_IsAuthorized()
    {
        await factory.ResetDataAsync();

        var user = await SeedDirectorAsync();

        var response = await NegotiateAsync(user);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadAsStringAsync();

        body.Should().Contain("connectionToken");
    }

    [PostgresFact]
    public async Task Negotiate_SalesAdvisor_IsAuthorized()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await factory.SeedUserAsync(
            "clerk_advisor",
            "advisor@test.local",
            UserRoleNames.SalesAdvisor);

        var response = await NegotiateAsync(user);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadAsStringAsync();

        body.Should().Contain("connectionToken");
    }

    [PostgresFact]
    public async Task Negotiate_MechanicPreparer_IsAuthorized()
    {
        await factory.ResetDataAsync();

        await SeedDirectorAsync();

        var user = await factory.SeedUserAsync(
            "clerk_mechanic",
            "mechanic@test.local",
            UserRoleNames.MechanicPreparer);

        var response = await NegotiateAsync(user);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadAsStringAsync();

        body.Should().Contain("connectionToken");
    }
}
