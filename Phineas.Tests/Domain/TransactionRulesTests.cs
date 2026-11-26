using FluentAssertions;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Domain;

public sealed class TransactionRulesTests
{
    [Theory]
    [InlineData(VehicleStatus.Available, true)]
    [InlineData(VehicleStatus.Reserved, true)]
    [InlineData(VehicleStatus.InInspection, false)]
    [InlineData(VehicleStatus.Cleaning, false)]
    [InlineData(VehicleStatus.Sold, false)]
    public void CanSellVehicle_OnlyAvailableOrReserved(VehicleStatus status, bool expected)
    {
        TransactionRules.CanSellVehicle(status).Should().Be(expected);
    }

    [Theory]
    [InlineData(TransactionStatus.Pending, true)]
    [InlineData(TransactionStatus.Approved, false)]
    [InlineData(TransactionStatus.Rejected, false)]
    public void IsOpen_OnlyPending(TransactionStatus status, bool expected)
    {
        TransactionRules.IsOpen(status).Should().Be(expected);
    }
}