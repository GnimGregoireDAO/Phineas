using FluentAssertions;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Tests.Application.Vehicles;

public sealed class VehicleSearchTermsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyInput_ReturnsEmptyQuery(string? search)
    {
        var query = VehicleSearchTerms.Parse(search);

        query.IsEmpty.Should().BeTrue();
        query.TextTerms.Should().BeEmpty();
        query.NumericTerms.Should().BeEmpty();
    }

    [Fact]
    public void Parse_SeparatesTextAndNumericTerms()
    {
        var query = VehicleSearchTerms.Parse("civic 2020");

        query.TextTerms.Should().Equal("civic");
        query.NumericTerms.Should().Equal(2020);
        query.IsEmpty.Should().BeFalse();
        query.Raw.Should().Be("civic 2020");
    }

    [Fact]
    public void Parse_SplitsEveryWordIntoItsOwnTerm()
    {
        var query = VehicleSearchTerms.Parse("témoin   moteur");

        query.TextTerms.Should().Equal("témoin", "moteur");
    }

    [Fact]
    public void Parse_DeduplicatesIgnoringCase()
    {
        var query = VehicleSearchTerms.Parse("Civic civic");

        query.TextTerms.Should().ContainSingle().Which.Should().Be("Civic");
    }

    [Fact]
    public void Parse_WildcardCharactersStayTextTerms()
    {
        var query = VehicleSearchTerms.Parse("Test% _x");

        query.TextTerms.Should().Equal("Test%", "_x");
        query.NumericTerms.Should().BeEmpty();
    }

    [Theory]
    [InlineData("a_b", "a\\_b")]
    [InlineData("100%", "100\\%")]
    [InlineData(@"c:\temp", @"c:\\temp")]
    public void EscapeLike_EscapesUnderscorePercentAndBackslash(
        string input,
        string expected) =>
        VehicleSearchTerms.EscapeLike(input).Should().Be(expected);
}