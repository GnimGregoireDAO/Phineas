namespace Phineas.Application.Users.DTOs;

public sealed record SyncCurrentUserResult(AppUserResponse User, bool WasCreated);
