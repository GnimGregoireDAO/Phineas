namespace Phineas.Application.Users.DTOs;


public sealed record AppUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    IReadOnlyList<string> Roles);
