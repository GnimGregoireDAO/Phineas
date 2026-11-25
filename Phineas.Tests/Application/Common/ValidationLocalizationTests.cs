using System.Globalization;
using FluentAssertions;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Validators;

namespace Phineas.Tests.Application.Common;

public sealed class ValidationLocalizationTests
{
    [Theory]
    [InlineData("en", "must not be empty")]
    [InlineData("fr", "ne doit pas être vide")]
    [InlineData("es", "vac")]
    public void NotEmptyMessage_FollowsCurrentUiCulture(string culture, string expectedFragment)
    {
        var original = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);

            var result = new SaveClientRequestValidator()
                .Validate(new SaveClientRequest(string.Empty, "client.test@example.com", null, null));

            result.Errors.Single(error => error.PropertyName == "Name")
                .ErrorMessage.Should().Contain(expectedFragment);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}