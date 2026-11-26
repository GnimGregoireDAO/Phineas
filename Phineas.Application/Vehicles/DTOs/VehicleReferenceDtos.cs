using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Read model of a reference make.</summary>
public sealed record VehicleMakeResponse(
    Guid Id,
    string Name,
    ReferenceSource Source,
    int UsedCount,
    bool IsActive);

/// <summary>Read model of a reference model.</summary>
public sealed record VehicleModelResponse(
    Guid Id,
    Guid MakeId,
    string MakeName,
    string Name,
    ReferenceSource Source,
    int UsedCount,
    bool IsActive);

/// <summary>Payload to register a make by hand.</summary>
public sealed record CreateVehicleMakeRequest(string Name);

/// <summary>Payload to register a model under an existing make.</summary>
public sealed record CreateVehicleModelRequest(Guid MakeId, string Name);

/// <summary>Payload merging a duplicate reference entry into the surviving one.</summary>
public sealed record MergeVehicleReferenceRequest(
    ReferenceKind Kind,
    Guid SourceId,
    Guid TargetId);

/// <summary>Which reference table a merge targets.</summary>
public enum ReferenceKind
{
    Make,
    Model
}

/// <summary>Which reference table an operation applies to.</summary>
public enum VehicleReferenceTable
{
    Make,
    Model
}
