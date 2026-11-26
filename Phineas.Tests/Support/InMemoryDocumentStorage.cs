using System.Collections.Concurrent;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Interfaces;

namespace Phineas.Tests.Support;

internal sealed class InMemoryDocumentStorage : IDocumentStorage
{
    private readonly ConcurrentDictionary<string, byte[]> files = new();

    public async Task<string> SaveAsync(Stream content, string contentType, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);

        var key = Guid.NewGuid().ToString("N");
        files[key] = copy.ToArray();

        return key;
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken) =>
        files.TryGetValue(storageKey, out var bytes)
            ? Task.FromResult<Stream>(new MemoryStream(bytes, writable: false))
            : throw new DocumentStorageException("The document content is unavailable.");

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        files.TryRemove(storageKey, out _);
        return Task.CompletedTask;
    }
}