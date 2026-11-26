using Phineas.Domain.Enums;

namespace Phineas.Domain.Rules;

public static class TransactionDecisionRules
{
    public const int RejectionReasonMaxLength = 2000;

    public static bool CanDecide(TransactionStatus status) => status == TransactionStatus.Pending;

    public static bool CanCompleteSale(VehicleStatus status) =>
        status is VehicleStatus.Available or VehicleStatus.Reserved or VehicleStatus.Sold;
}