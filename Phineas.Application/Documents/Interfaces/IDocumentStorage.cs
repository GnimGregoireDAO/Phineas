namespace Phineas.Application.Documents.Interfaces;

public interface IDocumentStorage
{
    Task<string> SaveAsync(Stream content, string contentType, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}