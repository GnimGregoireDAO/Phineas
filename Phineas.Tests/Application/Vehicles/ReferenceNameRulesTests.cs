using FluentAssertions;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Application.Vehicles;

public sealed class ReferenceNameRulesTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Normalize_EmptyInput_ReturnsEmpty(string? input, string expected) =>
        ReferenceNameRules.Normalize(input).Should().Be(expected);

    [Theory]
    [InlineData("honda", "Honda")]
    [InlineData("HONDA", "Honda")]
    [InlineData("  Honda  ", "Honda")]
    [InlineData("toyota   corolla", "Toyota Corolla")]
    public void Normalize_CasesAndSpacing_AreCanonicalized(string input, string expected) =>
        ReferenceNameRules.Normalize(input).Should().Be(expected);

    [Fact]
    public void Normalize_KeepsSeparatorsAndDigitsIntact()
    {
        // « CX-5 » must not become « Cx-5 »: names with digits or separators keep
        // their shape, uniqueness is carried by the comparison key.
        ReferenceNameRules.Normalize("CX-5").Should().Be("CX-5");
        ReferenceNameRules.Normalize("mazda3").Should().Be("Mazda3");
    }

    [Theory]
    [InlineData("honda", "HONDA")]
    [InlineData("  Honda ", "HONDA")]
    [InlineData("toyota   corolla", "TOYOTA COROLLA")]
    public void NormalizeKey_IgnoresCaseAndSpacing(string input, string expected) =>
        ReferenceNameRules.NormalizeKey(input).Should().Be(expected);

    [Fact]
    public void NormalizeKey_FoldsAccents()
    {
        // The reference vocabulary is French-friendly: the same key as the
        // `unaccent()` used by vehicle search.
        ReferenceNameRules.NormalizeKey("Citroën")
            .Should().Be(ReferenceNameRules.NormalizeKey("Citroen"));
    }

    [Fact]
    public void NormalizeKey_DiffersForDifferentNames() =>
        ReferenceNameRules.NormalizeKey("Civic")
            .Should().NotBe(ReferenceNameRules.NormalizeKey("Accord"));
}
