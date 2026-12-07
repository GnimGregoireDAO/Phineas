using Phineas.Domain.Entities;

namespace Phineas.Application.Users.Interfaces;

public interface IAppUserRepository
{
    Task<AppUser?> GetByClerkUserIdAsync(
        string? clerkUserId,
        CancellationToken cancellationToken);

    Task<(AppUser User, bool WasCreated)> UpsertAsync(
        AppUser user,
        string? initialRoleName,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken cancellationToken);

    Task<AppUser> AssignRoleAsync(
        Guid userId,
        string roleName,
        Guid actingUserId,
        CancellationToken cancellationToken);

    Task<AppUser?> GetByIdAsync(
    Guid userId,
    CancellationToken cancellationToken);
}
