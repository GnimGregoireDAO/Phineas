namespace Phineas.Api.Endpoints.Assistant.Contracts;

/// <summary>Natural-language vehicle inventory search input.</summary>
public sealed record AssistantSearchHttpRequest(
    string? Question,
    int? Page,
    int? PageSize,
    string? SortBy,
    bool? Descending);
