using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Options;
using Phineas.Infrastructure.Storage;

namespace Phineas.Tests.Infrastructure;

public sealed class DocumentStorageRegistrationTests
{
    [Fact]
    public void AddPhineasDocumentStorage_LocalProvider_ResolvesStorageAndDefaults()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["DocumentStorage:Provider"] = "Local",
            ["DocumentStorage:LocalRootPath"] = Path.Combine(Path.GetTempPath(), "phineas-registration")
        });

        provider.GetRequiredService<IDocumentStorage>().Should().BeOfType<LocalFileDocumentStorage>();
        var options = provider.GetRequiredService<IOptions<DocumentStorageOptions>>().Value;
        options.MaxFileSizeBytes.Should().Be(DocumentStorageOptions.DefaultMaxFileSizeBytes);
        options.AllowedContentTypes.Should().BeEquivalentTo("application/pdf", "image/jpeg", "image/png");
    }

    [Fact]
    public void AddPhineasDocumentStorage_UnknownProvider_FailsValidation()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["DocumentStorage:Provider"] = "Ftp"
        });

        var act = () => provider.GetRequiredService<IOptions<DocumentStorageSettings>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddPhineasDocumentStorage(configuration);

        return services.BuildServiceProvider();
    }
}