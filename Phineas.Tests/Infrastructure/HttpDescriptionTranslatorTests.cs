using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.Exceptions;
using Phineas.Infrastructure.Listings;

namespace Phineas.Tests.Infrastructure;

public sealed class HttpDescriptionTranslatorTests
{
    [Fact]
    public void Parse_ReadsTheTranslatedText()
    {
        var body = """{"choices":[{"message":{"content":"{\"text\":\" Clean vehicle, one owner. \"}"}}]}""";

        HttpDescriptionTranslator.Parse(body).Should().Be("Clean vehicle, one owner.");
    }

    [Theory]
    [InlineData("""{"choices":[]}""")]
    [InlineData("""{"choices":[{"message":{"content":"{\"text\":\"\"}"}}]}""")]
    [InlineData("not json")]
    public void Parse_InvalidAnswer_Throws(string body)
    {
        var act = () => HttpDescriptionTranslator.Parse(body);

        act.Should().Throw<ListingProviderInvalidResponseException>();
    }

    [Fact]
    public async Task TranslateAsync_Disabled_ThrowsUnavailableWithoutCallingTheProvider()
    {
        var translator = new HttpDescriptionTranslator(new HttpClient(), Options.Create(new ListingGeneratorOptions()));

        var act = () => translator.TranslateAsync("Texte", "en", CancellationToken.None);

        translator.IsEnabled.Should().BeFalse();
        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
    }
}