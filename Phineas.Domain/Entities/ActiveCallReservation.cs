namespace Phineas.Domain.Entities;

public class ActiveCallReservation
{
    public Guid UserId { get; private set; }

    public AppUser User { get; private set; } = null!;

    public Guid CallSessionId { get; private set; }

    public CallSession CallSession { get; private set; } = null!;

    private ActiveCallReservation()
    {
    }

    public ActiveCallReservation(
        Guid userId,
        CallSession callSession)
    {
        ArgumentNullException.ThrowIfNull(callSession);

        if (!callSession.IsParticipant(userId))
        {
            throw new ArgumentException(
                "The user is not a call participant.",
                nameof(userId));
        }

        if (callSession.IsTerminal())
        {
            throw new InvalidOperationException(
                "Cannot reserve a user for a terminated call.");
        }

        UserId = userId;
        CallSessionId = callSession.Id;
        CallSession = callSession;
    }
}
