using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Phineas.Application.Documents.Exceptions;
using Phineas.Infrastructure.Storage;

namespace Phineas.Tests.Infrastructure;

public sealed class S3CompatibleDocumentStorageTests
{
    private readonly Mock<IAmazonS3> client = new();
    private readonly S3CompatibleDocumentStorage storage;

    public S3CompatibleDocumentStorageTests()
    {
        storage = new S3CompatibleDocumentStorage(
            client.Object,
            Options.Create(new DocumentStorageSettings
            {
                Provider = DocumentStorageSettings.S3Provider,
                S3 = new S3StorageSettings { Bucket = "documents" }
            }));
    }

    [Fact]
    public async Task SaveAsync_PutsContentInBucketUnderOpaqueKey()
    {
        PutObjectRequest? sent = null;
        client
            .Setup(c => c.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse());

        var key = await storage.SaveAsync(new MemoryStream([1, 2, 3]), "application/pdf", CancellationToken.None);

        key.Should().MatchRegex("^[0-9a-f]{32}$");
        sent!.BucketName.Should().Be("documents");
        sent.Key.Should().Be(key);
        sent.ContentType.Should().Be("application/pdf");
    }

    [Fact]
    public async Task SaveAsync_ProviderFailure_ThrowsDocumentStorageException()
    {
        client
            .Setup(c => c.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("Service unavailable"));

        var act = () => storage.SaveAsync(new MemoryStream([1]), "application/pdf", CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<DocumentStorageException>()).Which;
        exception.Message.Should().NotContain("documents");
    }

    [Fact]
    public async Task OpenReadAsync_ReturnsObjectContent()
    {
        var key = Guid.NewGuid().ToString("N");
        client
            .Setup(c => c.GetObjectAsync(
                It.Is<GetObjectRequest>(request => request.BucketName == "documents" && request.Key == key),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetObjectResponse { ResponseStream = new MemoryStream([7, 8, 9]) });

        await using var stream = await storage.OpenReadAsync(key, CancellationToken.None);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        copy.ToArray().Should().Equal(7, 8, 9);
    }

    [Fact]
    public async Task OpenReadAsync_MissingObject_ThrowsDocumentStorageException()
    {
        client
            .Setup(c => c.GetObjectAsync(It.IsAny<GetObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("NoSuchKey") { StatusCode = HttpStatusCode.NotFound });

        var act = () => storage.OpenReadAsync(Guid.NewGuid().ToString("N"), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentStorageException>();
    }

    [Fact]
    public async Task DeleteAsync_MissingObject_DoesNotThrow()
    {
        client
            .Setup(c => c.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("NoSuchKey") { StatusCode = HttpStatusCode.NotFound });

        var act = () => storage.DeleteAsync(Guid.NewGuid().ToString("N"), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task OpenReadAsync_InvalidKey_IsRejectedWithoutCallingProvider()
    {
        var act = () => storage.OpenReadAsync("../secret", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
        client.Verify(c => c.GetObjectAsync(It.IsAny<GetObjectRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}