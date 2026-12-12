namespace Phineas.Api.Endpoints.Calling;

/// <summary>
/// Represents the number of unread missed calls.
/// </summary>
public sealed record MissedCallCountResponse(
    int Count);
