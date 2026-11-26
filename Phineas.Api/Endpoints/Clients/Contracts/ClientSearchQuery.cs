namespace Phineas.Api.Endpoints.Clients.Contracts;

/// <summary>Query parameters accepted by the client search endpoint.</summary>
public sealed record ClientSearchQuery
{
    /// <summary>Free-text search on name or e-mail.</summary>
    public string? Search { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size, clamped to 100.</summary>
    public int PageSize { get; init; } = 20;
}