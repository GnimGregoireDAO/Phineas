using Phineas.Domain.Entities;

namespace Phineas.Application.Users.Interfaces;

public interface IAppUserRepository
{
    Task<AppUser?> GetByClerkUserIdAsync(
        string? clerkUserId,
        CancellationToken cancellationToken);

    Task<(AppUser User, bool WasCreated)> UpsertAsync(
        AppUser user,
        CancellationToken cancellationToken);

    Task<AppUser> AssignRoleAsync(
        Guid userId,
        string roleName,
        Guid actingUserId,
        CancellationToken cancellationToken);
}
