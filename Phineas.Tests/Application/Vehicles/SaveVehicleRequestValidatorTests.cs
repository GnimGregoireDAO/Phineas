using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Validators;

namespace Phineas.Tests.Application.Vehicles;

public sealed class SaveVehicleRequestValidatorTests
{
    private readonly SaveVehicleRequestValidator validator = new();

    private static SaveVehicleRequest Valid() =>
        new("Honda", "Civic", 2022, 1000, "HGCD5F7K0MR123456", "Black", "Description");

    private async Task<ValidationResult> Validate(SaveVehicleRequest request) =>
        await validator.ValidateAsync(request, CancellationToken.None);

    [Fact]
    public async Task ValidRequest_Passes()
    {
        var result = await Validate(Valid());

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyMake_Fails(string make)
    {
        var result = await Validate(Valid() with { Make = make });

        result.Errors.Should().Contain(error => error.PropertyName == "Make");
    }

    [Fact]
    public async Task LongMake_Fails()
    {
        var result = await Validate(Valid() with { Make = new string('x', 101) });

        result.Errors.Should().Contain(error => error.PropertyName == "Make");
    }

    [Fact]
    public async Task EmptyModel_Fails()
    {
        var result = await Validate(Valid() with { Model = " " });

        result.Errors.Should().Contain(error => error.PropertyName == "Model");
    }

    [Theory]
    [InlineData(1885)]
    [InlineData(2300)]
    public async Task YearOutOfRange_Fails(int year)
    {
        var result = await Validate(Valid() with { Year = year });

        result.Errors.Should().Contain(error => error.PropertyName == "Year");
    }

    [Fact]
    public async Task NegativeMileage_Fails()
    {
        var result = await Validate(Valid() with { Mileage = -1 });

        result.Errors.Should().Contain(error => error.PropertyName == "Mileage");
    }

    [Theory]
    [InlineData("HGCD5F7K0MR12345")]
    [InlineData("HGCD5F7K0MR1234567")]
    [InlineData("IGCD5F7K0MR123456")]
    [InlineData("HGCD5F7K0MR12345!")]
    public async Task InvalidVin_Fails(string vin)
    {
        var result = await Validate(Valid() with { Vin = vin });

        result.Errors.Should().Contain(error => error.PropertyName == "Vin");
    }

    [Fact]
    public async Task LowercaseVin_IsAccepted()
    {
        var result = await Validate(Valid() with { Vin = "hgcd5f7k0mr123456" });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task NullVin_IsAllowed()
    {
        var result = await Validate(Valid() with { Vin = null });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task LongColor_Fails()
    {
        var result = await Validate(Valid() with { Color = new string('c', 51) });

        result.Errors.Should().Contain(error => error.PropertyName == "Color");
    }

    [Fact]
    public async Task LongDescription_Fails()
    {
        var result = await Validate(Valid() with { Description = new string('d', 2001) });

        result.Errors.Should().Contain(error => error.PropertyName == "Description");
    }
}
