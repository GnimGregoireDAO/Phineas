namespace Phineas.Api.Hubs.Calling;

/// <summary>
/// Represents a WebRTC session description.
/// </summary>
/// <param name="CallId">The call identifier.</param>
/// <param name="EndpointId">The private endpoint identifier.</param>
/// <param name="Generation">The media connection generation.</param>
/// <param name="Sdp">The session description payload.</param>
/// <param name="NegotiationId">
/// Identifies the SDP offer and its corresponding answer.
/// </param>
/// <param name="ScreenStreamId">The optional screen-sharing media stream identifier.</param>
public sealed record SessionDescriptionInput(
    Guid CallId,
    Guid EndpointId,
    int Generation,
    string Sdp,
    Guid NegotiationId,
    string? ScreenStreamId = null);
