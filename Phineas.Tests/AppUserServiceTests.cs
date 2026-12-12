using FluentAssertions;
using Moq;
using Phineas.Application.Users.DTOs;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Users.Interfaces;
using Phineas.Application.Users.Options;
using Phineas.Application.Users.Services;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Tests;

public class AppUserServiceTests
{
    private readonly Mock<IAppUserRepository> repository = new();

    private AppUserService CreateService(params string[] bootstrapEmails) =>
        new(repository.Object, new BootstrapDirectorSettings(bootstrapEmails));

    private AppUserService CreateServiceWithDefaultRole(
        string defaultSelfSignupRole,
        params string[] bootstrapEmails) =>
        new(repository.Object, new BootstrapDirectorSettings(
            bootstrapEmails,
            defaultSelfSignupRole,
            demoDataOnly: true));

    private static SyncCurrentUserRequest CreateRequest(string email) =>
        new() { ClerkUserId = "user_1", Email = email, DisplayName = "Test" };

    private AppUser? capturedUser;

    private void CaptureUpsert(bool wasCreated = true) =>
        repository
            .Setup(repo => repo.UpsertAsync(It.IsAny<AppUser>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback<AppUser, string?, CancellationToken>((user, _, _) => capturedUser = user)
            .ReturnsAsync(() => (capturedUser!, wasCreated));

    [Theory]
    [InlineData("", "a@example.com")]
    [InlineData("   ", "a@example.com")]
    public async Task Synchronize_EmptyClerkId_Throws(string clerkUserId, string email)
    {
        var action = async () => await CreateService().SynchronizeCurrentUserAsync(
            new SyncCurrentUserRequest { ClerkUserId = clerkUserId, Email = email }, CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("Name <a@example.com>")]
    public async Task Synchronize_InvalidEmail_Throws(string email)
    {
        var action = async () => await CreateService().SynchronizeCurrentUserAsync(
            CreateRequest(email), CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Synchronize_BlankDisplayName_UsesEmailPrefix()
    {
        CaptureUpsert();

        await CreateService().SynchronizeCurrentUserAsync(
            new SyncCurrentUserRequest { ClerkUserId = "user_1", Email = "jane.doe@example.com", DisplayName = "  " },
            CancellationToken.None);

        capturedUser!.DisplayName.Should().Be("jane.doe");
    }

    [Fact]
    public async Task Synchronize_LongDisplayName_IsTruncatedTo200()
    {
        CaptureUpsert();

        await CreateService().SynchronizeCurrentUserAsync(
            new SyncCurrentUserRequest
            {
                ClerkUserId = "user_1",
                Email = "a@example.com",
                DisplayName = new string('x', 300)
            },
            CancellationToken.None);

        capturedUser!.DisplayName.Should().HaveLength(200);
    }

    [Fact]
    public async Task Synchronize_TrimsAndLowerCasesEmail()
    {
        CaptureUpsert();

        await CreateService().SynchronizeCurrentUserAsync(
            CreateRequest("  Jane@Example.COM "), CancellationToken.None);

        capturedUser!.Email.Should().Be("jane@example.com");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Synchronize_ReturnsWasCreatedFromRepository(bool wasCreated)
    {
        CaptureUpsert(wasCreated);

        var result = await CreateService().SynchronizeCurrentUserAsync(
            CreateRequest("a@example.com"), CancellationToken.None);

        result.WasCreated.Should().Be(wasCreated);
    }

    [Fact]
    public async Task Synchronize_NewUserWithBootstrapEmail_RequestsDirectorRole()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "boss@example.com", DisplayName = "Boss" };
        repository
            .Setup(repo => repo.UpsertAsync(It.IsAny<AppUser>(), UserRoleNames.Director, It.IsAny<CancellationToken>()))
            .ReturnsAsync((user, true));

        await CreateService("BOSS@example.com").SynchronizeCurrentUserAsync(
            CreateRequest("boss@example.com"), CancellationToken.None);

        repository.Verify(repo => repo.UpsertAsync(
            It.IsAny<AppUser>(), UserRoleNames.Director, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Synchronize_NewUserWithOtherEmail_RequestsNoRole()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "other@example.com", DisplayName = "Other" };
        repository
            .Setup(repo => repo.UpsertAsync(It.IsAny<AppUser>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((user, true));

        await CreateService("boss@example.com").SynchronizeCurrentUserAsync(
            CreateRequest("other@example.com"), CancellationToken.None);

        repository.Verify(repo => repo.UpsertAsync(
            It.IsAny<AppUser>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Synchronize_NewUser_RequestsConfiguredSalesAdvisorRole()
    {
        var user = new AppUser
        {
            ClerkUserId = "user_1",
            Email = "other@example.com",
            DisplayName = "Other"
        };
        repository
            .Setup(repo => repo.UpsertAsync(
                It.IsAny<AppUser>(),
                UserRoleNames.SalesAdvisor,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((user, true));

        await CreateServiceWithDefaultRole(UserRoleNames.SalesAdvisor)
            .SynchronizeCurrentUserAsync(CreateRequest("other@example.com"), CancellationToken.None);

        repository.Verify(repo => repo.UpsertAsync(
            It.IsAny<AppUser>(),
            UserRoleNames.SalesAdvisor,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Synchronize_BootstrapDirectorEmail_TakesPrecedenceOverDefaultRole()
    {
        var user = new AppUser
        {
            ClerkUserId = "user_1",
            Email = "director@example.com",
            DisplayName = "Director"
        };
        repository
            .Setup(repo => repo.UpsertAsync(
                It.IsAny<AppUser>(),
                UserRoleNames.Director,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((user, true));

        await CreateServiceWithDefaultRole(
                UserRoleNames.SalesAdvisor,
                "director@example.com")
            .SynchronizeCurrentUserAsync(CreateRequest("director@example.com"), CancellationToken.None);

        repository.Verify(repo => repo.UpsertAsync(
            It.IsAny<AppUser>(),
            UserRoleNames.Director,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void BootstrapSettings_RejectsRoleThatCouldGrantElevatedAccess()
    {
        var action = () => new BootstrapDirectorSettings(
            [],
            UserRoleNames.Director,
            demoDataOnly: true);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*Only the SalesAdvisor role*");
    }

    [Fact]
    public void BootstrapSettings_WithoutDefaultRoleLeavesNewUsersPending()
    {
        var settings = new BootstrapDirectorSettings([], null);

        settings.DefaultSelfSignupRole.Should().BeNull();
    }

    [Fact]
    public void BootstrapSettings_ProductionDefaultsNewUsersToSalesAdvisorInDemoEnvironment()
    {
        var settings = BootstrapDirectorSettings.ForEnvironment(
            [],
            defaultSelfSignupRole: null,
            demoDataOnly: false,
            isProduction: true);

        settings.DefaultSelfSignupRole.Should().Be(UserRoleNames.SalesAdvisor);
    }

    [Fact]
    public void BootstrapSettings_NonProductionKeepsNewUsersPendingWithoutDemoConfiguration()
    {
        var settings = BootstrapDirectorSettings.ForEnvironment(
            [],
            defaultSelfSignupRole: null,
            demoDataOnly: false,
            isProduction: false);

        settings.DefaultSelfSignupRole.Should().BeNull();
    }

    [Fact]
    public void BootstrapSettings_ProductionCanExplicitlyKeepNewUsersPending()
    {
        var settings = BootstrapDirectorSettings.ForEnvironment(
            [],
            defaultSelfSignupRole: "Pending",
            demoDataOnly: false,
            isProduction: true);

        settings.DefaultSelfSignupRole.Should().BeNull();
    }

    [Fact]
    public void BootstrapSettings_RejectsSelfSignupRoleWithoutDemoDataDeclaration()
    {
        var action = () => new BootstrapDirectorSettings([], UserRoleNames.SalesAdvisor);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*demo-only data declaration*");
    }

    [Fact]
    public async Task AssignRole_UnknownActingUser_ThrowsUserNotFound()
    {
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("ghost", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppUser?)null);

        var action = async () => await CreateService().AssignRoleAsync(
            Guid.NewGuid(), UserRoleNames.SalesAdvisor, "ghost", CancellationToken.None);

        await action.Should().ThrowAsync<UserNotFoundException>();
    }

    [Fact]
    public async Task AssignRole_ValidRole_CallsRepositoryWithActingUserId()
    {
        var acting = new AppUser { ClerkUserId = "user_1", Email = "a@example.com", DisplayName = "Acting" };
        var target = new AppUser { ClerkUserId = "user_2", Email = "b@example.com", DisplayName = "Target" };
        repository
            .Setup(repo => repo.GetByClerkUserIdAsync("user_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(acting);
        repository
            .Setup(repo => repo.AssignRoleAsync(target.Id, UserRoleNames.SalesAdvisor, acting.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);

        var response = await CreateService().AssignRoleAsync(
            target.Id, UserRoleNames.SalesAdvisor, "user_1", CancellationToken.None);

        response.Id.Should().Be(target.Id);
        repository.VerifyAll();
    }

    [Fact]
    public async Task ListUsers_MapsRolesInStableOrder()
    {
        var user = new AppUser { ClerkUserId = "user_1", Email = "a@example.com", DisplayName = "A" };
        user.Roles.Add(new Role { Name = UserRoleNames.SalesAdvisor });
        repository
            .Setup(repo => repo.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([user]);

        var users = await CreateService().ListUsersAsync(CancellationToken.None);

        users.Should().ContainSingle().Which.Roles.Should().Equal(UserRoleNames.SalesAdvisor);
    }
}
