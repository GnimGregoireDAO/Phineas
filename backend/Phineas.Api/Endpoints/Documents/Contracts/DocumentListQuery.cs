namespace Phineas.Api.Endpoints.Documents.Contracts;

/// <summary>Query parameters of the document list; exactly one parent identifier is required.</summary>
public sealed record DocumentListQuery
{
    /// <summary>Client whose documents are listed.</summary>
    public Guid? ClientId { get; init; }

    /// <summary>Vehicle whose documents are listed.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Transaction whose documents are listed.</summary>
    public Guid? TransactionId { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size, clamped to 100.</summary>
    public int PageSize { get; init; } = 20;
}