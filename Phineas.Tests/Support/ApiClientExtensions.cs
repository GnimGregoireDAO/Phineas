using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Tests.Support;

internal static class ApiClientExtensions
{
    /// <summary>
    /// Attaches the identity the TestAuthHandler reads. Headers travel with the
    /// request so parallel tests cannot leak an identity into each other.
    /// </summary>
    public static HttpRequestMessage AsUser(
        this HttpRequestMessage request,
        string subject,
        string email,
        string name = "Test User")
    {
        request.Headers.Add(TestAuthHandler.SubjectHeader, subject);
        request.Headers.Add(TestAuthHandler.EmailHeader, email);
        request.Headers.Add(TestAuthHandler.NameHeader, name);

        return request;
    }

    /// <summary>Serializes a JSON body for a request.</summary>
    public static HttpRequestMessage WithJson(
        this HttpRequestMessage request,
        object payload)
    {
        request.Content = new StringContent(
            System.Text.Json.JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        return request;
    }

    /// <summary>Creates a local profile (and its role, when supplied) straight in the database.</summary>
    public static async Task<AppUser> SeedUserAsync(
        this PhineasApiFactory factory,
        string clerkUserId,
        string email,
        string? roleName,
        CancellationToken cancellationToken = default)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAppUserRepository>();

        var (user, _) = await repository.UpsertAsync(
            new AppUser
            {
                ClerkUserId = clerkUserId,
                Email = email,
                DisplayName = email.Split('@')[0]
            },
            roleName,
            cancellationToken);

        return user;
    }
}
