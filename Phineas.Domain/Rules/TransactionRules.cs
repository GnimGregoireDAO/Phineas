using Phineas.Domain.Enums;

namespace Phineas.Domain.Rules;

public static class TransactionRules
{
    public static bool CanSellVehicle(VehicleStatus status) =>
        status is VehicleStatus.Available or VehicleStatus.Reserved;

    public static bool IsOpen(TransactionStatus status) => status == TransactionStatus.Pending;
}