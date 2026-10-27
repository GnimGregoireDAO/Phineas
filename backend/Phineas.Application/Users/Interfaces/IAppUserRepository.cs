using Phineas.Domain.Entities;

namespace Phineas.Application.Users.Interfaces;

public interface IAppUserRepository
{
    Task<AppUser?> GetByClerkUserIdAsync(
        string clerkUserId,
        CancellationToken cancellationToken);
    
    Task<(AppUser User, bool WasCreated)> UpsertAsync(
        AppUser user,
        string accountType,
        CancellationToken cancellationToken);
}
