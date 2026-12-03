namespace Phineas.Domain.Entities;

public sealed class AssistantAuditEvent
{
    public Guid CorrelationId { get; set; }
    public Guid ActorUserId { get; set; }
    public required string ActorRoles { get; set; }
    public required string Scope { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required string Provider { get; set; }
    public required string Model { get; set; }
    public required string Outcome { get; set; }
    public string? SanitizedFilters { get; set; }
    public int? ResultCount { get; set; }
    public long? DurationMilliseconds { get; set; }
}
