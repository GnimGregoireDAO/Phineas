namespace Phineas.Domain.Entities;

public sealed class CallInvitationAttempt
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public AppUser User { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    private CallInvitationAttempt()
    {
    }

    public CallInvitationAttempt(
        Guid userId,
        DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "The user identifier cannot be empty.",
                nameof(userId));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAt = createdAt.ToUniversalTime();
    }
}
