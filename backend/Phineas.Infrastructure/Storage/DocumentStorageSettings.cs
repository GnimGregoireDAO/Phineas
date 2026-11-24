namespace Phineas.Infrastructure.Storage;

internal sealed class DocumentStorageSettings
{
    public const string LocalProvider = "Local";
    public const string S3Provider = "S3";

    public string Provider { get; set; } = LocalProvider;

    public string LocalRootPath { get; set; } = string.Empty;

    public S3StorageSettings S3 { get; set; } = new();

    public bool UsesLocal => string.Equals(Provider, LocalProvider, StringComparison.OrdinalIgnoreCase);

    public bool UsesS3 => string.Equals(Provider, S3Provider, StringComparison.OrdinalIgnoreCase);

    public static string DefaultLocalRootPath()
    {
        var baseFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(baseFolder))
        {
            baseFolder = Path.GetTempPath();
        }

        return Path.Combine(baseFolder, "Phineas", "documents");
    }
}