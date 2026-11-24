using FluentAssertions;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Validators;

namespace Phineas.Tests.Application.Clients;

public sealed class SaveClientRequestValidatorTests
{
    private readonly SaveClientRequestValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("514 555-0000")]
    [InlineData("+1 (514) 555.0000")]
    public void Validate_ValidRequest_HasNoErrors(string? phone)
    {
        var result = validator.Validate(new SaveClientRequest("Client Test", "client.test@example.com", phone, null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_MissingNameAndBadEmail_ReportsBothFields()
    {
        var result = validator.Validate(new SaveClientRequest("", "pas-un-courriel", null, null));

        result.Errors.Select(error => error.PropertyName).Should().Contain(["Name", "Email"]);
    }

    [Fact]
    public void Validate_TooLongFields_AreRejected()
    {
        var result = validator.Validate(new SaveClientRequest(
            new string('a', SaveClientRequestValidator.NameMaxLength + 1),
            "client.test@example.com",
            new string('1', SaveClientRequestValidator.PhoneMaxLength + 1),
            new string('a', SaveClientRequestValidator.AddressMaxLength + 1)));

        result.Errors.Select(error => error.PropertyName).Should().Contain(["Name", "Phone", "Address"]);
    }
}