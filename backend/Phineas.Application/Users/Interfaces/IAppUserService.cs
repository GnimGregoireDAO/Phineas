using Phineas.Application.Users.DTOs;

namespace Phineas.Application.Users.Interfaces;


public interface IAppUserService
{
    Task<SyncCurrentUserResult> SynchronizeCurrentUserAsync(
        SyncCurrentUserRequest request,
        CancellationToken cancellationToken);


    Task<AppUserResponse?> GetCurrentUserAsync(
        string clerkUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AppUserResponse>> ListUsersAsync(CancellationToken cancellationToken);

    Task<AppUserResponse> AssignRoleAsync(
        Guid userId, string roleName, string actingClerkUserId, CancellationToken cancellationToken);
}
