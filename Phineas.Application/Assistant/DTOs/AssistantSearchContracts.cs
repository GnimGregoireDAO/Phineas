using Phineas.Domain.Enums;

namespace Phineas.Application.Assistant.DTOs;

public enum AssistantIntentOutcome
{
    Search,
    Clarification,
    Unsupported
}

public sealed record AssistantSearchRequest(
    string Question,
    int? Page = null,
    int? PageSize = null,
    string? SortBy = null,
    bool? Descending = null);

public sealed record VehicleSearchIntent
{
    public AssistantIntentOutcome Outcome { get; init; }
    public string? Clarification { get; init; }
    public string? Make { get; init; }
    public string? Model { get; init; }
    public int? YearFrom { get; init; }
    public int? YearTo { get; init; }
    public int? MileageFrom { get; init; }
    public int? MileageTo { get; init; }
    public string? Color { get; init; }
    public VehicleStatus? Status { get; init; }
    public string? SortBy { get; init; }
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AssistantVehicleResult(
    Guid Id,
    string Make,
    string Model,
    int Year,
    string? Color,
    int Mileage,
    VehicleStatus Status);

public sealed record AssistantSearchResponse(
    Guid CorrelationId,
    AssistantIntentOutcome Outcome,
    string Message,
    IReadOnlyList<AssistantVehicleResult> Vehicles,
    int Page,
    int PageSize,
    int TotalCount,
    string? SortBy = null,
    bool Descending = false);

public sealed record AssistantAuditRecord(
    Guid CorrelationId,
    Guid ActorUserId,
    string ActorRoles,
    string Scope,
    DateTimeOffset CreatedAt,
    string Provider,
    string Model,
    string Outcome,
    int? ResultCount,
    string? SanitizedFilters,
    long? DurationMilliseconds);

public sealed record AssistantAuditPage(
    IReadOnlyList<AssistantAuditRecord> Items,
    int Page,
    int PageSize,
    int TotalCount);
