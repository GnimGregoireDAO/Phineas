namespace Phineas.Application.Users.DTOs;

public sealed record AssignRoleRequest
{
    public required string RoleName { get; init; }
}