namespace Phineas.Domain.Enums;

public enum CallTerminationReason
{
    HangUp = 0,
    Declined = 1,
    Cancelled = 2,
    RingingTimeout = 3,
    ReconnectionTimeout = 4,
    MediaConnectionFailed = 5,
    SignedOut = 6,
    AccessRevoked = 7,
    ConnectionTimeout = 8,
    HeartbeatTimeout = 9
}
