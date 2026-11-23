using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Users.Exceptions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests;

// Utilise la meme base PostgreSQL que le fixture : on serialise pour eviter
// les TRUNCATE concurrents entre classes de test.
[Collection("postgres")]
public class AppUserRepositoryTests
{
    private readonly string _connectionString = Environment.GetEnvironmentVariable("PHINEAS_TEST_CONNECTION") ??
                              throw new InvalidOperationException("The variable is null");
    [Fact]
    public async Task UpsertAsync_FirstUser_BecomesDirector_SecondUser_HasNoRole()
    {
        using var provider = await CreateProviderAsync();
        using var firstWriteScope = provider.CreateAsyncScope();
        using var secondWriteScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();

        var firstWriteContext = firstWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var secondWriteContext = secondWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var appUser1 = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "test1@gmail.com", DisplayName = "Rooney" };
        var appUser2 = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "test2@gmail.com", DisplayName = "Cristiano" };

        var userTest1 = new AppUserRepository(firstWriteContext);
        var userTest2 = new AppUserRepository(secondWriteContext);

        await userTest1.UpsertAsync(appUser1, null, CancellationToken.None);
        await userTest2.UpsertAsync(appUser2, null, CancellationToken.None);

        var firstUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "test1@gmail.com");
        var secondUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "test2@gmail.com");

        firstUser.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
        secondUser.Roles.Should().BeEmpty();

    }
    [Fact]
    public async Task UpsertAsync_ExistingDirector_KeepsRoleAndUpdatesProfile()
    {
        using var provider = await CreateProviderAsync();
        using var firstWriteScope = provider.CreateAsyncScope();
        using var secondWriteScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var firstWriteContext = firstWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var secondWriteContext = secondWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var appUser1 = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "test1@gmail.com", DisplayName = "Vega" };
        var appUser2 = new AppUser
        { ClerkUserId = appUser1.ClerkUserId, Email = appUser1.Email, DisplayName = "Messi" };

        var userTest1 = new AppUserRepository(firstWriteContext);
        var userTest2 = new AppUserRepository(secondWriteContext);

        await userTest1.UpsertAsync(appUser1, null, CancellationToken.None);
        await userTest2.UpsertAsync(appUser2, null, CancellationToken.None);

        var firstUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "test1@gmail.com");
        var secondUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "test1@gmail.com");

        firstUser.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
        secondUser.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
        secondUser.DisplayName.Should().Be("Messi");

    }

    [Fact]
    public async Task DirectorAssignRoleAsyncToAProfile()
    {
        using var provider = await CreateProviderAsync();
        using var firstWriteScope = provider.CreateAsyncScope();
        using var secondWriteScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var firstWriteContext = firstWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var secondWriteContext = secondWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var directorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "director@gmail.com", DisplayName = "Vega" };
        var userPending = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "employe@gmail.com", DisplayName = "Tom" };
        var director = new AppUserRepository(firstWriteContext);
        var user = new AppUserRepository(secondWriteContext);

        await director.UpsertAsync(directorUser, null, CancellationToken.None);
        await user.UpsertAsync(userPending, null, CancellationToken.None);

        await director.AssignRoleAsync(
            userPending.Id,
            UserRoleNames.MechanicPreparer,
            directorUser.Id,
            CancellationToken.None);

        var readDirector = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "director@gmail.com");
        var readUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "employe@gmail.com");

        readDirector.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
        readUser.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.MechanicPreparer);
    }

    [Fact]
    public async Task DirectorAssignRoleAsyncToItSelf()
    {
        using var provider = await CreateProviderAsync();
        using var writeScope = provider.CreateAsyncScope();
        var writeContext = writeScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var repository = new AppUserRepository(writeContext);

        var directorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "director@gmail.com", DisplayName = "Vega" };
        var secondDirectorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "seconddirector@gmail.com", DisplayName = "Rigel" };

        await repository.UpsertAsync(directorUser, null, CancellationToken.None);
        await repository.UpsertAsync(secondDirectorUser, null, CancellationToken.None);

        await repository.AssignRoleAsync(
            secondDirectorUser.Id,
            UserRoleNames.Director,
            directorUser.Id,
            CancellationToken.None);

        var action = async () => await repository.AssignRoleAsync(
            directorUser.Id,
            UserRoleNames.SalesAdvisor,
            directorUser.Id,
            CancellationToken.None);

        await action.Should().ThrowAsync<LastDirectorException>()
            .WithMessage("*cannot remove their own role*");
    }

    [Fact]
    public async Task DirectorAssignRoleConcurrency()
    {
        using var provider = await CreateProviderAsync();
        using var firstWriteScope = provider.CreateAsyncScope();
        using var secondWriteScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var firstWriteContext = firstWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var secondWriteContext = secondWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var firstDirectorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "director@gmail.com", DisplayName = "Vega" };
        var secondDirectorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "seconddirector@gmail.com", DisplayName = "Rigel" };
        var firstDirector = new AppUserRepository(firstWriteContext);
        var secondDirector = new AppUserRepository(secondWriteContext);

        await firstDirector.UpsertAsync(firstDirectorUser, null, CancellationToken.None);
        await secondDirector.UpsertAsync(secondDirectorUser, null, CancellationToken.None);

        await firstDirector.AssignRoleAsync(
            secondDirectorUser.Id,
            UserRoleNames.Director,
            firstDirectorUser.Id,
            CancellationToken.None);


        var results = await Task.WhenAll(
            Task.Run(async () =>
            {
                try
                {
                    await Task.Run(() => firstDirector.AssignRoleAsync(
                        secondDirectorUser.Id,
                        UserRoleNames.SalesAdvisor,
                        firstDirectorUser.Id,
                        CancellationToken.None));
                    return true;
                }
                catch (LastDirectorException)
                {
                    return false;
                }
            }),
            Task.Run(async () =>
            {
                try
                {
                    await Task.Run(() => secondDirector.AssignRoleAsync(
                        firstDirectorUser.Id,
                        UserRoleNames.SalesAdvisor,
                        secondDirectorUser.Id,
                        CancellationToken.None));
                    return true;
                }
                catch (LastDirectorException)
                {
                    return false;
                }
            }));

        results.Count(succeeded => succeeded).Should().Be(1);

        var directorCount = await readContext.AppUsers.CountAsync(
            user => user.Roles.Any(role => role.Name == UserRoleNames.Director));
        directorCount.Should().Be(1);
    }

    [Fact]
    public async Task AssignRoleAsync_UnknownRole_ThrowsInvalidRoleException()
    {
        using var provider = await CreateProviderAsync();
        using var firstWriteScope = provider.CreateAsyncScope();
        var firstWriteContext = firstWriteScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        var directorUser = new AppUser
        { ClerkUserId = Guid.NewGuid().ToString(), Email = "director@gmail.com", DisplayName = "Vega" };
        var director = new AppUserRepository(firstWriteContext);

        await director.UpsertAsync(directorUser, null, CancellationToken.None);

        var action = async () => await director.AssignRoleAsync(
            directorUser.Id,
            "roleInexistant",
            directorUser.Id,
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidRoleException>().WithMessage("*role does not exist*");

    }

    [Fact]
    public async Task UpsertAsync_BootstrapRoleOnNewUser_GrantsDirectorEvenWhenADirectorExists()
    {
        using var provider = await CreateProviderAsync();
        using var firstScope = provider.CreateAsyncScope();
        using var secondScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var first = new AppUserRepository(firstScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var second = new AppUserRepository(secondScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        await first.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "first@gmail.com", DisplayName = "First" },
            null,
            CancellationToken.None);
        await second.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "boot@gmail.com", DisplayName = "Boot" },
            UserRoleNames.Director,
            CancellationToken.None);

        var bootUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "boot@gmail.com");

        bootUser.Roles.Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
    }

    [Fact]
    public async Task UpsertAsync_BootstrapRoleOnExistingUser_DoesNotChangeRoles()
    {
        using var provider = await CreateProviderAsync();
        using var firstScope = provider.CreateAsyncScope();
        using var secondScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var first = new AppUserRepository(firstScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var second = new AppUserRepository(secondScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var clerkUserId = Guid.NewGuid().ToString();

        await first.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "first@gmail.com", DisplayName = "First" },
            null,
            CancellationToken.None);
        await first.UpsertAsync(
            new AppUser { ClerkUserId = clerkUserId, Email = "late@gmail.com", DisplayName = "Late" },
            null,
            CancellationToken.None);
        await second.UpsertAsync(
            new AppUser { ClerkUserId = clerkUserId, Email = "late@gmail.com", DisplayName = "Late" },
            UserRoleNames.Director,
            CancellationToken.None);

        var lateUser = await readContext.AppUsers
            .Include(user => user.Roles)
            .SingleAsync(user => user.Email == "late@gmail.com");

        lateUser.Roles.Should().BeEmpty();
    }

    [Fact]
    public async Task ListAsync_ReturnsUsersWithRolesOrderedByDisplayName()
    {
        using var provider = await CreateProviderAsync();
        using var writeScope = provider.CreateAsyncScope();
        var repository = new AppUserRepository(writeScope.ServiceProvider.GetRequiredService<PhineasDbContext>());

        await repository.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "b@gmail.com", DisplayName = "Bravo" },
            null,
            CancellationToken.None);
        await repository.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "a@gmail.com", DisplayName = "Alpha" },
            null,
            CancellationToken.None);

        var users = await repository.ListAsync(CancellationToken.None);

        users.Select(user => user.DisplayName).Should().Equal("Alpha", "Bravo");
        users.Single(user => user.DisplayName == "Bravo").Roles
            .Should().ContainSingle().Which.Name.Should().Be(UserRoleNames.Director);
        users.Single(user => user.DisplayName == "Alpha").Roles.Should().BeEmpty();
    }

    [Fact]
    public async Task UpsertAsync_CreateThenUpdate_KeepsSingleRow()
    {
        using var provider = await CreateProviderAsync();
        using var writeScope = provider.CreateAsyncScope();
        using var readScope = provider.CreateAsyncScope();
        var repository = new AppUserRepository(writeScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var readContext = readScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var clerkUserId = Guid.NewGuid().ToString();

        var (_, wasCreated) = await repository.UpsertAsync(
            new AppUser { ClerkUserId = clerkUserId, Email = "same@gmail.com", DisplayName = "Before" },
            null,
            CancellationToken.None);
        var (_, wasCreatedAgain) = await repository.UpsertAsync(
            new AppUser { ClerkUserId = clerkUserId, Email = "same@gmail.com", DisplayName = "After" },
            null,
            CancellationToken.None);

        wasCreated.Should().BeTrue();
        wasCreatedAgain.Should().BeFalse();
        var rows = await readContext.AppUsers.Where(user => user.ClerkUserId == clerkUserId).ToListAsync();
        rows.Should().ContainSingle().Which.DisplayName.Should().Be("After");
    }

    [Fact]
    public async Task UpsertAsync_SameEmailForAnotherClerkUser_ThrowsAppUserConflictException()
    {
        using var provider = await CreateProviderAsync();
        using var firstScope = provider.CreateAsyncScope();
        using var secondScope = provider.CreateAsyncScope();
        var firstRepository = new AppUserRepository(firstScope.ServiceProvider.GetRequiredService<PhineasDbContext>());
        var secondRepository = new AppUserRepository(secondScope.ServiceProvider.GetRequiredService<PhineasDbContext>());

        await firstRepository.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "taken@gmail.com", DisplayName = "First" },
            null,
            CancellationToken.None);

        var action = async () => await secondRepository.UpsertAsync(
            new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "taken@gmail.com", DisplayName = "Second" },
            null,
            CancellationToken.None);

        await action.Should().ThrowAsync<AppUserConflictException>().WithMessage("*already linked*");
    }

    private async Task<ServiceProvider> CreateProviderAsync()
    {
        var service = new ServiceCollection();
        service.AddDbContext<PhineasDbContext>(option =>
            option.UseNpgsql(_connectionString)
                .UseSnakeCaseNamingConvention());

        var provider = service.BuildServiceProvider();

        using var setupScope = provider.CreateScope();

        var setupContext = setupScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        await setupContext.Database.MigrateAsync();
        await setupContext.Database.ExecuteSqlRawAsync("TRUNCATE app_users, app_user_roles CASCADE;");

        return provider;
    }

}