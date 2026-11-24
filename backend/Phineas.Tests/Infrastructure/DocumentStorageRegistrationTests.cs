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

    [Fact]
    public void AddPhineasDocumentStorage_S3Provider_ResolvesS3Storage()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["DocumentStorage:Provider"] = "S3",
            ["DocumentStorage:S3:ServiceUrl"] = "http://127.0.0.1:54321/storage/v1/s3",
            ["DocumentStorage:S3:Region"] = "local",
            ["DocumentStorage:S3:Bucket"] = "documents",
            ["DocumentStorage:S3:AccessKeyId"] = "test-access-key",
            ["DocumentStorage:S3:SecretAccessKey"] = "test-secret-key"
        });

        provider.GetRequiredService<IDocumentStorage>().Should().BeOfType<S3CompatibleDocumentStorage>();
    }

    [Fact]
    public void AddPhineasDocumentStorage_S3WithoutBucket_FailsValidation()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["DocumentStorage:Provider"] = "S3",
            ["DocumentStorage:S3:ServiceUrl"] = "http://127.0.0.1:54321/storage/v1/s3"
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