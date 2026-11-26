using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Interfaces;

namespace Phineas.Infrastructure.Storage;

internal sealed class S3CompatibleDocumentStorage(
    IAmazonS3 client,
    IOptions<DocumentStorageSettings> settings) : IDocumentStorage
{
    private readonly string bucket = settings.Value.S3.Bucket;

    public async Task<string> SaveAsync(Stream content, string contentType, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        var key = StorageKeys.Create();

        try
        {
            await client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = bucket,
                    Key = key,
                    InputStream = content,
                    ContentType = contentType,
                    AutoCloseStream = false
                },
                cancellationToken);

            return key;
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            throw new DocumentStorageException("The document could not be stored.", exception);
        }
    }

    public async Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        StorageKeys.EnsureValid(storageKey);

        try
        {
            var response = await client.GetObjectAsync(
                new GetObjectRequest { BucketName = bucket, Key = storageKey },
                cancellationToken);

            return response.ResponseStream;
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            throw new DocumentStorageException("The document content is unavailable.", exception);
        }
    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        StorageKeys.EnsureValid(storageKey);

        try
        {
            await client.DeleteObjectAsync(
                new DeleteObjectRequest { BucketName = bucket, Key = storageKey },
                cancellationToken);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
        }
        catch (Exception exception) when (IsProviderFailure(exception))
        {
            throw new DocumentStorageException("The document could not be deleted.", exception);
        }
    }

    private static bool IsProviderFailure(Exception exception) =>
        exception is AmazonServiceException or AmazonClientException or HttpRequestException;
}