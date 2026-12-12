using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Calling;

/// <summary>
/// Identifies the client instance and media connection generation.
/// </summary>
public sealed record MediaConnectionInput(
    Guid EndpointId,
    [param: Range(1, int.MaxValue)]
    int Generation);
