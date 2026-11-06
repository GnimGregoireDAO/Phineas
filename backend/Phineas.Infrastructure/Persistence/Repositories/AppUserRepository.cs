using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Entities;


namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class AppUserRepository(PhineasDbContext dbContext) : IAppUserRepository
{
    public Task<AppUser?> GetByClerkUserIdAsync(
        string clerkUserId,
        CancellationToken cancellationToken) =>
        dbContext.AppUsers
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.ClerkUserId == clerkUserId, cancellationToken);

    public async Task<(AppUser User, bool WasCreated)> UpsertAsync(
        AppUser user,
        CancellationToken cancellationToken)
    {
        var clerkUserId = user.ClerkUserId;
        var email = user.Email;
        var displayName = user.DisplayName;
        var existingUser = await GetByClerkUserIdAsync(clerkUserId, cancellationToken);
        var wasCreated = existingUser is null;

        if (existingUser is null)
        {
            dbContext.AppUsers.Add(user);
        }
        else
        {
            existingUser.Email = user.Email;
            existingUser.DisplayName = user.DisplayName;
            user = existingUser;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsClerkUserIdConflict(exception))
        {
            dbContext.ChangeTracker.Clear();
            user = await GetByClerkUserIdAsync(clerkUserId, cancellationToken)
                ?? throw new AppUserConflictException(
                    "The email address is already linked to another account.");
            user.Email = email;
            user.DisplayName = displayName;
            await dbContext.SaveChangesAsync(cancellationToken);
            wasCreated = false;
        }

        return (user, wasCreated);
    }

    private static bool IsClerkUserIdConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_app_users_clerk_user_id"
        };
}