using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Options;

namespace Phineas.Infrastructure.Storage;

public static class DocumentStorageRegistration
{
    public const string SectionName = "DocumentStorage";

    public static IServiceCollection AddPhineasDocumentStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        services.AddOptions<DocumentStorageOptions>()
            .Bind(section)
            .Validate(
                options => options.MaxFileSizeBytes > 0 && options.AllowedContentTypes.Length > 0,
                "DocumentStorage:MaxFileSizeBytes must be positive and at least one content type must be allowed.")
            .ValidateOnStart();

        services.AddSingleton(provider => provider.GetRequiredService<IOptions<DocumentStorageOptions>>().Value);

        services.AddOptions<DocumentStorageSettings>()
            .Bind(section)
            .PostConfigure(settings =>
            {
                if (string.IsNullOrWhiteSpace(settings.LocalRootPath))
                {
                    settings.LocalRootPath = DocumentStorageSettings.DefaultLocalRootPath();
                }
            })
            .Validate(
                settings => settings.UsesLocal || settings.UsesS3,
                "DocumentStorage:Provider must be 'Local' or 'S3'.")
            .Validate(
                settings => !settings.UsesLocal || Path.IsPathRooted(settings.LocalRootPath),
                "DocumentStorage:LocalRootPath must be an absolute path.")
            .Validate(
                settings => !settings.UsesS3
                    || (Uri.TryCreate(settings.S3.ServiceUrl, UriKind.Absolute, out _)
                        && !string.IsNullOrWhiteSpace(settings.S3.Bucket)
                        && !string.IsNullOrWhiteSpace(settings.S3.AccessKeyId)
                        && !string.IsNullOrWhiteSpace(settings.S3.SecretAccessKey)),
                "DocumentStorage:S3 requires ServiceUrl, Bucket, AccessKeyId and SecretAccessKey.")
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(provider =>
        {
            var s3 = provider.GetRequiredService<IOptions<DocumentStorageSettings>>().Value.S3;
            var config = new AmazonS3Config
            {
                ServiceURL = s3.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = s3.Region,
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            };

            return new AmazonS3Client(new BasicAWSCredentials(s3.AccessKeyId, s3.SecretAccessKey), config);
        });

        services.AddSingleton<IDocumentStorage>(provider =>
            provider.GetRequiredService<IOptions<DocumentStorageSettings>>().Value.UsesS3
                ? ActivatorUtilities.CreateInstance<S3CompatibleDocumentStorage>(provider)
                : ActivatorUtilities.CreateInstance<LocalFileDocumentStorage>(provider));

        return services;
    }
}