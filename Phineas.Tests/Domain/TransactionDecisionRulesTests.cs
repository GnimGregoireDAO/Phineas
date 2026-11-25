using FluentAssertions;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Domain;

public sealed class TransactionDecisionRulesTests
{
    [Theory]
    [InlineData(TransactionStatus.Pending, true)]
    [InlineData(TransactionStatus.Approved, false)]
    [InlineData(TransactionStatus.Rejected, false)]
    public void CanDecide_OnlyPending(TransactionStatus status, bool expected)
    {
        TransactionDecisionRules.CanDecide(status).Should().Be(expected);
    }

    [Theory]
    [InlineData(VehicleStatus.Available, true)]
    [InlineData(VehicleStatus.Reserved, true)]
    [InlineData(VehicleStatus.Sold, true)]
    [InlineData(VehicleStatus.InInspection, false)]
    [InlineData(VehicleStatus.Cleaning, false)]
    public void CanCompleteSale_ExcludesVehiclesBackInPreparation(VehicleStatus status, bool expected)
    {
        TransactionDecisionRules.CanCompleteSale(status).Should().Be(expected);
    }
}