using FluentAssertions;
using FluentValidation;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Validation;

namespace Phineas.Tests.Application.Common;

public sealed class ValidatorExtensionsTests
{
    private sealed record SampleRequest(string Name, int Year);

    private sealed class SampleRequestValidator : AbstractValidator<SampleRequest>
    {
        public SampleRequestValidator()
        {
            RuleFor(request => request.Name).NotEmpty().MinimumLength(3);
            RuleFor(request => request.Year).GreaterThan(1885);
        }
    }

    [Fact]
    public async Task ValidateOrThrowAsync_WithValidInstance_DoesNotThrow()
    {
        var act = () => new SampleRequestValidator()
            .ValidateOrThrowAsync(new SampleRequest("Honda", 2022), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ValidateOrThrowAsync_WithInvalidInstance_GroupsErrorsByCamelCaseProperty()
    {
        var act = () => new SampleRequestValidator()
            .ValidateOrThrowAsync(new SampleRequest(string.Empty, 1800), CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Keys.Should().BeEquivalentTo("name", "year");
        exception.Errors["name"].Should().HaveCount(2);
    }
}