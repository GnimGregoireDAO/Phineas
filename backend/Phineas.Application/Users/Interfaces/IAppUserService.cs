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
}
