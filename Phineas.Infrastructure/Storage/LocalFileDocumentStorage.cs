using Microsoft.Extensions.Options;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Interfaces;

namespace Phineas.Infrastructure.Storage;

internal sealed class LocalFileDocumentStorage(IOptions<DocumentStorageSettings> settings) : IDocumentStorage
{
    private const int BufferSize = 81920;
    private const int KeyLength = 32;

    private readonly string root = Path.GetFullPath(settings.Value.LocalRootPath);

    public async Task<string> SaveAsync(Stream content, string contentType, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        var key = Guid.NewGuid().ToString("N");
        var tempPath = Path.Combine(root, $".{key}.tmp");

        try
        {
            Directory.CreateDirectory(root);

            await using (var file = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                useAsync: true))
            {
                await content.CopyToAsync(file, cancellationToken);
            }

            File.Move(tempPath, PathFor(key));

            return key;
        }
        catch (OperationCanceledException)
        {
            TryDelete(tempPath);
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(tempPath);
            throw new DocumentStorageException("The document could not be stored.", exception);
        }
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        EnsureValidKey(storageKey);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Stream stream = new FileStream(
                PathFor(storageKey),
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                useAsync: true);

            return Task.FromResult(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentStorageException("The document content is unavailable.", exception);
        }
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        EnsureValidKey(storageKey);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            File.Delete(PathFor(storageKey));
        }
        catch (DirectoryNotFoundException)
        {
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentStorageException("The document could not be deleted.", exception);
        }

        return Task.CompletedTask;
    }

    private string PathFor(string storageKey) => Path.Combine(root, storageKey);

    private static void EnsureValidKey(string storageKey)
    {
        if (storageKey is not { Length: KeyLength } || !storageKey.All(IsLowerHex))
        {
            throw new ArgumentException("The storage key is invalid.", nameof(storageKey));
        }
    }

    private static bool IsLowerHex(char character) =>
        character is >= '0' and <= '9' or >= 'a' and <= 'f';

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}