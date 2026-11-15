using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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