namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Outcome of resolving a typed make/model: the reference ids plus the canonical
/// labels to store on the vehicle (so « HONDA » is persisted as « Honda »).
/// </summary>
public sealed record ResolvedVehicleMakeModel(
    Guid MakeId,
    Guid ModelId,
    string CanonicalMake,
    string CanonicalModel);
