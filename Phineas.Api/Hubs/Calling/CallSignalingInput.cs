namespace Phineas.Api.Hubs.Calling;

/// <summary>
/// Identifies an authorized call endpoint.
/// </summary>
/// <param name="CallId">The call identifier.</param>
/// <param name="EndpointId">The private endpoint identifier.</param>
/// <param name="Generation">The media connection generation.</param>
public sealed record CallSignalingInput(
    Guid CallId,
    Guid EndpointId,
    int Generation);
