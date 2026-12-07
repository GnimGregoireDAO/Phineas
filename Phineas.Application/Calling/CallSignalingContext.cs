namespace Phineas.Application.Calling;

public sealed record CallSignalingContext(
    Guid CallId,
    Guid CurrentUserId,
    Guid OtherUserId,
    string CurrentEndpointHash,
    string OtherEndpointHash,
    int Generation);
