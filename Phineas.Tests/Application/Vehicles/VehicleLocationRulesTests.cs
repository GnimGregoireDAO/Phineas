using FluentAssertions;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Application.Vehicles;

public sealed class VehicleLocationRulesTests
{
    [Fact]
    public void BuildCallNumber_BuildsTheExpectedLabel() =>
        VehicleLocationRules.BuildCallNumber("MTL", ParkingZone.Workshop, "B", 3, 12)
            .Should().Be("MTL-WS-B03-12");

    [Theory]
    [InlineData("mtl", "b", 3, 12, "MTL-WS-B03-12")]
    [InlineData(" MTL ", " B ", 3, 12, "MTL-WS-B03-12")]
    public void BuildCallNumber_NormalizesCaseAndSpacing(
        string siteCode,
        string aisle,
        int row,
        int position,
        string expected) =>
        VehicleLocationRules.BuildCallNumber(siteCode, ParkingZone.Workshop, aisle, row, position)
            .Should().Be(expected);

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void BuildCallNumber_RejectsCoordinatesOutOfRange(int coordinate) =>
        ((Action)(() => VehicleLocationRules.BuildCallNumber("MTL", ParkingZone.Workshop, "B", coordinate, 12)))
            .Should().Throw<ArgumentException>();

    [Fact]
    public void BuildCallNumber_RejectsEmptySiteOrAisle() =>
        ((Action)(() => VehicleLocationRules.BuildCallNumber("", ParkingZone.Workshop, "B", 3, 12)))
            .Should().Throw<ArgumentException>();
}
