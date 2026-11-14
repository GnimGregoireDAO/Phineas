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
    [Fact]
    public async Task UpsertAsync_FirstUser_BecomesDirector_SecondUser_HasNoRole()
    {
        var connectionString = Environment.GetEnvironmentVariable("PHINEAS_TEST_CONNECTION") ??
                               throw new InvalidOperationException("The variable is null");

        var service = new ServiceCollection();
        service.AddDbContext<PhineasDbContext>(option =>
            option.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());

        using var provider = service.BuildServiceProvider();
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();
        using var thirdScope = provider.CreateScope();
        using var fourthScope = provider.CreateScope();

        var setupContext = firstScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var firstRequestContext = secondScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var secondRequestContext = thirdScope.ServiceProvider.GetRequiredService<PhineasDbContext>();
        var readContext = fourthScope.ServiceProvider.GetRequiredService<PhineasDbContext>();

        await setupContext.Database.MigrateAsync();
        await setupContext.Database.ExecuteSqlRawAsync("TRUNCATE app_users, app_user_roles CASCADE;");

        var appUser1 = new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "test1@gmail.com", DisplayName = "Rooney" };
        var appUser2 = new AppUser { ClerkUserId = Guid.NewGuid().ToString(), Email = "test2@gmail.com", DisplayName = "Cristiano" };

        var userTest1 = new AppUserRepository(firstRequestContext);
        var userTest2 = new AppUserRepository(secondRequestContext);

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
}