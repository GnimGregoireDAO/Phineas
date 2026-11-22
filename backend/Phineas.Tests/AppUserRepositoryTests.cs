using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Users.Exceptions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;

namespace Phineas.Tests;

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

        await userTest1.UpsertAsync(appUser1, CancellationToken.None);
        await userTest2.UpsertAsync(appUser2, CancellationToken.None);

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

        await userTest1.UpsertAsync(appUser1, CancellationToken.None);
        await userTest2.UpsertAsync(appUser2, CancellationToken.None);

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

        await director.UpsertAsync(directorUser, CancellationToken.None);
        await user.UpsertAsync(userPending, CancellationToken.None);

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

        await repository.UpsertAsync(directorUser, CancellationToken.None);
        await repository.UpsertAsync(secondDirectorUser, CancellationToken.None);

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

        await firstDirector.UpsertAsync(firstDirectorUser, CancellationToken.None);
        await secondDirector.UpsertAsync(secondDirectorUser, CancellationToken.None);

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

        await director.UpsertAsync(directorUser, CancellationToken.None);

        var action = async () => await director.AssignRoleAsync(
            directorUser.Id,
            "roleInexistant",
            directorUser.Id,
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidRoleException>().WithMessage("*The user was not found.*");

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