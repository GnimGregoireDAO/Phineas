using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Domain;

public sealed class VehicleStatusRulesTests
{
    public static TheoryData<VehicleStatus, VehicleStatus> AllowedTransitions => new()
    {
        { VehicleStatus.InInspection, VehicleStatus.Cleaning },
        { VehicleStatus.Cleaning, VehicleStatus.Available },
        { VehicleStatus.Cleaning, VehicleStatus.InInspection },
        { VehicleStatus.Available, VehicleStatus.Reserved },
        { VehicleStatus.Available, VehicleStatus.Cleaning },
        { VehicleStatus.Reserved, VehicleStatus.Available },
        { VehicleStatus.Reserved, VehicleStatus.Sold }
    };

    [Theory]
    [MemberData(nameof(AllowedTransitions))]
    public void IsTransitionAllowed_AllowedPair_ReturnsTrue(
        VehicleStatus from,
        VehicleStatus to) =>
        VehicleStatusRules.IsTransitionAllowed(from, to).Should().BeTrue();

    [Theory]
    [InlineData(VehicleStatus.InInspection, VehicleStatus.Available)]
    [InlineData(VehicleStatus.InInspection, VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InInspection, VehicleStatus.Sold)]
    [InlineData(VehicleStatus.Cleaning, VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.Cleaning, VehicleStatus.Sold)]
    [InlineData(VehicleStatus.Available, VehicleStatus.Sold)]
    [InlineData(VehicleStatus.Available, VehicleStatus.InInspection)]
    [InlineData(VehicleStatus.Reserved, VehicleStatus.InInspection)]
    [InlineData(VehicleStatus.Reserved, VehicleStatus.Cleaning)]
    [InlineData(VehicleStatus.Sold, VehicleStatus.Available)]
    [InlineData(VehicleStatus.Sold, VehicleStatus.InInspection)]
    [InlineData(VehicleStatus.Sold, VehicleStatus.Cleaning)]
    [InlineData(VehicleStatus.Sold, VehicleStatus.Reserved)]
    public void IsTransitionAllowed_ForbiddenPair_ReturnsFalse(
        VehicleStatus from,
        VehicleStatus to) =>
        VehicleStatusRules.IsTransitionAllowed(from, to).Should().BeFalse();

    [Theory]
    [InlineData(VehicleStatus.InInspection, VehicleStatus.InInspection)]
    [InlineData(VehicleStatus.Cleaning, VehicleStatus.Cleaning)]
    [InlineData(VehicleStatus.Available, VehicleStatus.Available)]
    [InlineData(VehicleStatus.Reserved, VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.Sold, VehicleStatus.Sold)]
    public void IsTransitionAllowed_SameStatus_ReturnsFalse(
        VehicleStatus from,
        VehicleStatus to) =>
        VehicleStatusRules.IsTransitionAllowed(from, to).Should().BeFalse();

    [Theory]
    [InlineData(UserRoleNames.Director, VehicleStatus.InInspection, true)]
    [InlineData(UserRoleNames.Director, VehicleStatus.Cleaning, true)]
    [InlineData(UserRoleNames.Director, VehicleStatus.Available, true)]
    [InlineData(UserRoleNames.Director, VehicleStatus.Reserved, true)]
    [InlineData(UserRoleNames.Director, VehicleStatus.Sold, true)]
    [InlineData(UserRoleNames.SalesAdvisor, VehicleStatus.InInspection, true)]
    [InlineData(UserRoleNames.SalesAdvisor, VehicleStatus.Cleaning, true)]
    [InlineData(UserRoleNames.SalesAdvisor, VehicleStatus.Available, true)]
    [InlineData(UserRoleNames.SalesAdvisor, VehicleStatus.Reserved, true)]
    [InlineData(UserRoleNames.SalesAdvisor, VehicleStatus.Sold, true)]
    [InlineData(UserRoleNames.MechanicPreparer, VehicleStatus.InInspection, true)]
    [InlineData(UserRoleNames.MechanicPreparer, VehicleStatus.Cleaning, true)]
    [InlineData(UserRoleNames.MechanicPreparer, VehicleStatus.Available, true)]
    [InlineData(UserRoleNames.MechanicPreparer, VehicleStatus.Reserved, false)]
    [InlineData(UserRoleNames.MechanicPreparer, VehicleStatus.Sold, false)]
    [InlineData("UnknownRole", VehicleStatus.Available, false)]
    public void CanRoleSetStatus_KnownRoleAndTarget_ReturnsExpected(
        string role,
        VehicleStatus target,
        bool expected) =>
        VehicleStatusRules.CanRoleSetStatus(role, target).Should().Be(expected);
}
