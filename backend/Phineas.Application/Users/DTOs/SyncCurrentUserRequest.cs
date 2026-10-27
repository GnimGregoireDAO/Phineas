namespace Phineas.Application.Users.DTOs;

public sealed record SyncCurrentUserRequest
{
    public required string ClerkUserId { get; init; }
    
    public required string Email { get; init; }

    public string? DisplayName { get; init; }

    public required string AccountType { get; init; }
}
