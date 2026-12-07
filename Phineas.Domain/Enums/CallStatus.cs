namespace Phineas.Domain.Enums;

public enum CallStatus
{
    Ringing = 0,
    Connecting = 1,
    Active = 2,
    Reconnecting = 3,
    Completed = 4,
    Missed = 5,
    Declined = 6,
    Cancelled = 7,
    Failed = 8
}
