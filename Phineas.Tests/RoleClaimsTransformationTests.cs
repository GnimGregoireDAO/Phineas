using System.Security.Claims;
using FluentAssertions;
using Moq;
using Phineas.Api.Authorization;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Tests;

public class RoleClaimsTransformationTests
{
    private readonly Mock<IAppUserRepository> repository = new();

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "Test"));

    [Fact]
    public async Task Transform_KnownUser_AddsOneRoleClaimPerRole()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "a@example.com", DisplayName = "A" };
        user.Roles.Add(new Role { Name = UserRoleNames.Director });
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await new RoleClaimsTransformation(repository.Object)
            .TransformAsync(CreatePrincipal(new Claim("sub", "user_1")));

        result.IsInRole(UserRoleNames.Director).Should().BeTrue();
    }

    [Fact]
    public async Task Transform_UnknownUser_AddsNoRole()
    {
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppUser?)null);

        var result = await new RoleClaimsTransformation(repository.Object)
            .TransformAsync(CreatePrincipal(new Claim("sub", "user_1")));

        result.HasClaim(claim => claim.Type == "role").Should().BeFalse();
    }

    [Fact]
    public async Task Transform_ClientSuppliedRoleClaim_IsIgnored()
    {
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppUser?)null);
        var principal = CreatePrincipal(new Claim("sub", "user_1"), new Claim("role", "Director"));

        var result = await new RoleClaimsTransformation(repository.Object).TransformAsync(principal);

        result.IsInRole(UserRoleNames.Director).Should().BeFalse();
    }

    [Fact]
    public async Task Transform_ClientSuppliedAppUserId_IsIgnored()
    {
        var user = new AppUser
        {
            ClerkUserId = "user_1",
            Email = "a@example.com",
            DisplayName = "A"
        };

        user.Roles.Add(new Role
        {
            Name = UserRoleNames.Director
        });

        repository
            .Setup(repo => repo.GetByClerkUserIdAsync(
                "user_1",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var fakeUserId = Guid.NewGuid();

        var principal = CreatePrincipal(
            new Claim("sub", "user_1"),
            new Claim("app_user_id", fakeUserId.ToString()));

        var result = await new RoleClaimsTransformation(
                repository.Object)
            .TransformAsync(principal);

        result.FindAll("app_user_id")
            .Should()
            .ContainSingle()
            .Which.Value.Should().Be(user.Id.ToString());
    }

    [Fact]
    public async Task Transform_InactiveUser_AddsNoRole()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "a@example.com", DisplayName = "A", IsActive = false };
        user.Roles.Add(new Role { Name = UserRoleNames.Director });
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await new RoleClaimsTransformation(repository.Object)
            .TransformAsync(CreatePrincipal(new Claim("sub", "user_1")));

        result.IsInRole(UserRoleNames.Director).Should().BeFalse();
    }

    [Fact]
    public async Task Transform_CalledTwice_QueriesTheDatabaseOnce()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "a@example.com", DisplayName = "A" };
        user.Roles.Add(new Role { Name = UserRoleNames.Director });
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        var transformation = new RoleClaimsTransformation(repository.Object);

        var once = await transformation.TransformAsync(CreatePrincipal(new Claim("sub", "user_1")));
        var twice = await transformation.TransformAsync(once);

        twice.FindAll("role").Should().ContainSingle();
        repository.Verify(
            repo => repo.GetByClerkUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
