namespace Phineas.Api.Hubs.Calling;

/// <summary>
/// Represents a WebRTC ICE candidate.
/// </summary>
/// <param name="CallId">The call identifier.</param>
/// <param name="EndpointId">The private endpoint identifier.</param>
/// <param name="Generation">The media connection generation.</param>
/// <param name="Candidate">The ICE candidate payload.</param>
/// <param name="SdpMid">The media identifier.</param>
/// <param name="SdpMLineIndex">The media description index.</param>
/// <param name="UsernameFragment">The ICE username fragment.</param>
public sealed record IceCandidateInput(
    Guid CallId,
    Guid EndpointId,
    int Generation,
    string Candidate,
    string? SdpMid,
    int? SdpMLineIndex,
    string? UsernameFragment);
