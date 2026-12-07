using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class AppUserRepository(PhineasDbContext dbContext) : IAppUserRepository
{
    private const long DirectorBootstrapLockId = 7849419;
    public Task<AppUser?> GetByClerkUserIdAsync(
        string? clerkUserId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(clerkUserId))
        {
            return Task.FromResult<AppUser?>(null);
        }
        return dbContext.AppUsers
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.ClerkUserId == clerkUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.AppUsers
            .AsNoTracking()
            .Include(user => user.Roles)
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .ToListAsync(cancellationToken);

    public async Task<(AppUser User, bool WasCreated)> UpsertAsync(
        AppUser user,
        string? initialRoleName,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(@lockId)",
            [new NpgsqlParameter("lockId", DirectorBootstrapLockId)],
            cancellationToken);

        var clerkUserId = user.ClerkUserId;
        var existingUser = await GetByClerkUserIdAsync(clerkUserId, cancellationToken);
        var wasCreated = existingUser is null;


        if (existingUser is null)
        {
            var roleToGrant = initialRoleName;
            if (roleToGrant is null)
            {
                var directorExists = await dbContext.AppUsers.AnyAsync(appUser =>
                    appUser.Roles.Any(role => role.Name == UserRoleNames.Director), cancellationToken);
                roleToGrant = directorExists ? null : UserRoleNames.Director;
            }

            if (roleToGrant is not null)
            {
                var role = await dbContext.Roles.FirstOrDefaultAsync(candidate => candidate.Name == roleToGrant, cancellationToken);
                user.Roles.Add(role ?? throw new InvalidOperationException($"The {roleToGrant} role is missing from the roles table. Apply the database migrations."));
            }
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
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsEmailConflict(exception))
        {
            throw new AppUserConflictException("The email address is already linked to another account.");
        }
        catch (DbUpdateException exception) when (IsClerkUserIdConflict(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
            user = await GetByClerkUserIdAsync(clerkUserId, cancellationToken)
                   ?? throw new AppUserConflictException(
                       "The user could not be found after a unique constraint conflict");
            wasCreated = false;
        }

        return (user, wasCreated);
    }

    public async Task<AppUser> AssignRoleAsync(Guid userId, string roleName, Guid actingUserId, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(@lockId)",
            [new NpgsqlParameter("lockId", DirectorBootstrapLockId)],
            cancellationToken);
        var userWithRole = await dbContext.AppUsers
                .Include(user => user.Roles)
                .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken)
                           ?? throw new UserNotFoundException("The user was not found.");

        var existRole = await dbContext.Roles
            .FirstOrDefaultAsync(role => role.Name == roleName, cancellationToken);
        if (existRole == null)
        {
            throw new InvalidRoleException("The role does not exist.");
        }

        var estDirectorActuellement = userWithRole.Roles.Any(role => role.Name == UserRoleNames.Director);
        var devientNonDirector = roleName != UserRoleNames.Director;


        if (estDirectorActuellement && devientNonDirector)
        {
            if (actingUserId == userId) throw new LastDirectorException("A Director cannot remove their own role.");

            var autresDirectors = await dbContext.AppUsers.CountAsync(
                user => user.Id != userId && user.Roles.Any(role => role.Name == UserRoleNames.Director),
                cancellationToken);
            if (autresDirectors == 0) throw new LastDirectorException("At least one Director must remain.");
        }

        userWithRole.Roles.Clear();
        userWithRole.Roles.Add(existRole);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return userWithRole;
    }
    public Task<AppUser?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.AppUsers
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    private static bool IsEmailConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_app_users_email"
        };

    private static bool IsClerkUserIdConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_app_users_clerk_user_id"
        };

}