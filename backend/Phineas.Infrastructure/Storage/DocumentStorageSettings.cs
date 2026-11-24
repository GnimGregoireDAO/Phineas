namespace Phineas.Infrastructure.Storage;

internal sealed class DocumentStorageSettings
{
    public const string LocalProvider = "Local";

    public string Provider { get; set; } = LocalProvider;

    public string LocalRootPath { get; set; } = string.Empty;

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