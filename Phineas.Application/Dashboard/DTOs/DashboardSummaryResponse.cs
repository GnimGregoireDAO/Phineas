using Phineas.Domain.Enums;

namespace Phineas.Application.Dashboard.DTOs;

public sealed record DashboardSummaryResponse(
    IReadOnlyList<StatusCount> VehiclesByStatus,
    int TotalVehicles,
    IReadOnlyList<RecentStatusChange> RecentStatusChanges);

public sealed record StatusCount(VehicleStatus Status, int Count);

public sealed record RecentStatusChange(
    Guid VehicleId,
    string VehicleLabel,
    VehicleStatus PreviousStatus,
    VehicleStatus NewStatus,
    DateTimeOffset ChangedAt,
    string ChangedByName);
