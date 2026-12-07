namespace Phineas.Api.Endpoints.Calling;

/// <summary>
/// Identifies the client instance controlling a call.
/// </summary>
public sealed record CallEndpointInput(
    Guid EndpointId);