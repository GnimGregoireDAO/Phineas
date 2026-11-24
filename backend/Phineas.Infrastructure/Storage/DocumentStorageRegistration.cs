using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Options;
using Microsoft.Extensions.Options;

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
                settings => string.Equals(
                    settings.Provider,
                    DocumentStorageSettings.LocalProvider,
                    StringComparison.OrdinalIgnoreCase),
                "DocumentStorage:Provider must be 'Local' until the production provider is approved.")
            .Validate(
                settings => Path.IsPathRooted(settings.LocalRootPath),
                "DocumentStorage:LocalRootPath must be an absolute path.")
            .ValidateOnStart();

        services.AddSingleton(provider => provider.GetRequiredService<IOptions<DocumentStorageOptions>>().Value);
        services.AddSingleton<IDocumentStorage, LocalFileDocumentStorage>();

        return services;
    }
}