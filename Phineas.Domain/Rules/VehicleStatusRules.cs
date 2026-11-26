using Phineas.Domain.Constants;
using Phineas.Domain.Enums;

namespace Phineas.Domain.Rules;

/// <summary>
/// Pure rules describing which vehicle status changes are allowed and which
/// roles may assign a given status.
/// </summary>
public static class VehicleStatusRules
{
    private static readonly IReadOnlyDictionary<VehicleStatus, VehicleStatus[]> AllowedTransitions =
        new Dictionary<VehicleStatus, VehicleStatus[]>
        {
            [VehicleStatus.InInspection] = [VehicleStatus.Cleaning],
            [VehicleStatus.Cleaning] = [VehicleStatus.Available, VehicleStatus.InInspection],
            [VehicleStatus.Available] = [VehicleStatus.Reserved, VehicleStatus.Cleaning],
            [VehicleStatus.Reserved] = [VehicleStatus.Available, VehicleStatus.Sold],
            [VehicleStatus.Sold] = []
        };

    public static bool IsTransitionAllowed(VehicleStatus from, VehicleStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);

    /// <summary>
    /// Returns <c>true</c> when the role may assign the target status. A Director or
    /// SalesAdvisor may reach every status; MechanicPreparer stays inside the
    /// preparation statuses.
    /// </summary>
    public static bool CanRoleSetStatus(string role, VehicleStatus target)
    {
        if (target is VehicleStatus.Reserved or VehicleStatus.Sold)
        {
            return role is UserRoleNames.Director or UserRoleNames.SalesAdvisor;
        }

        return role is
            UserRoleNames.Director or
            UserRoleNames.SalesAdvisor or
            UserRoleNames.MechanicPreparer;
    }

    /// <summary>Returns every status a role is allowed to assign.</summary>
    public static IReadOnlyCollection<VehicleStatus> AllowedTargetsForRole(string role) =>
        Enum.GetValues<VehicleStatus>()
            .Where(target => CanRoleSetStatus(role, target))
            .ToArray();
}
