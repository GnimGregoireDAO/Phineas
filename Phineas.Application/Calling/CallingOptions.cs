namespace Phineas.Application.Calling;

public sealed class CallingOptions
{
    public const string SectionName = "Calling";

    public int RingingTimeoutSeconds { get; set; } = 30;

    public int ReconnectionTimeoutSeconds { get; set; } = 30;

    public int ConnectionTimeoutSeconds { get; set; } = 30;

    public int HeartbeatIntervalSeconds { get; set; } = 10;

    public int HeartbeatTimeoutSeconds { get; set; } = 60;

    public CallRateLimitingOptions RateLimiting { get; set; }
        = new();

    public TimeSpan RingingTimeout =>
        TimeSpan.FromSeconds(RingingTimeoutSeconds);

    public TimeSpan ReconnectionTimeout =>
        TimeSpan.FromSeconds(ReconnectionTimeoutSeconds);

    public TimeSpan ConnectionTimeout =>
        TimeSpan.FromSeconds(ConnectionTimeoutSeconds);

    public TimeSpan HeartbeatInterval =>
        TimeSpan.FromSeconds(HeartbeatIntervalSeconds);

    public TimeSpan HeartbeatTimeout =>
        TimeSpan.FromSeconds(HeartbeatTimeoutSeconds);
}

public sealed class CallRateLimitingOptions
{
    public int PermitLimit { get; set; } = 5;

    public int WindowSeconds { get; set; } = 60;

    public TimeSpan Window =>
        TimeSpan.FromSeconds(WindowSeconds);
}
