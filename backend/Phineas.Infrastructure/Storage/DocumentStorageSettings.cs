namespace Phineas.Infrastructure.Storage;

internal sealed class DocumentStorageSettings
{
    public const string LocalProvider = "Local";

    public string Provider { get; set; } = LocalProvider;

    public string LocalRootPath { get; set; } = string.Empty;

    public static string DefaultLocalRootPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Phineas",
            "documents");
}