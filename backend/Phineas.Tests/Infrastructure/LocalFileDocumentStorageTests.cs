using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Documents.Exceptions;
using Phineas.Infrastructure.Storage;

namespace Phineas.Tests.Infrastructure;

public sealed class LocalFileDocumentStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"phineas-storage-{Guid.NewGuid():N}");
    private readonly LocalFileDocumentStorage storage;

    public LocalFileDocumentStorageTests()
    {
        storage = new LocalFileDocumentStorage(Options.Create(new DocumentStorageSettings { LocalRootPath = root }));
    }

    [Fact]
    public async Task SaveAsync_ThenOpenRead_ReturnsSameContentUnderOpaqueKey()
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.7 contenu de test");

        var key = await storage.SaveAsync(new MemoryStream(bytes), "application/pdf", CancellationToken.None);

        key.Should().MatchRegex("^[0-9a-f]{32}$");
        Directory.GetFiles(root, "*.tmp", SearchOption.AllDirectories).Should().BeEmpty();

        await using var stream = await storage.OpenReadAsync(key, CancellationToken.None);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        copy.ToArray().Should().Equal(bytes);
    }

    [Fact]
    public async Task DeleteAsync_RemovesContent()
    {
        var key = await storage.SaveAsync(new MemoryStream([1, 2, 3]), "image/png", CancellationToken.None);

        await storage.DeleteAsync(key, CancellationToken.None);

        var act = () => storage.OpenReadAsync(key, CancellationToken.None);
        await act.Should().ThrowAsync<DocumentStorageException>();
    }

    [Fact]
    public async Task DeleteAsync_MissingContent_DoesNotThrow()
    {
        var act = () => storage.DeleteAsync(Guid.NewGuid().ToString("N"), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task OpenReadAsync_MissingContent_ThrowsDocumentStorageExceptionWithoutPath()
    {
        var act = () => storage.OpenReadAsync(Guid.NewGuid().ToString("N"), CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<DocumentStorageException>()).Which;
        exception.Message.Should().NotContain(root);
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("abc")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("0123456789abcdef0123456789abcdeg")]
    [InlineData("")]
    public async Task OpenReadAsync_InvalidKey_IsRejected(string key)
    {
        var act = () => storage.OpenReadAsync(key, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task DeleteAsync_InvalidKey_IsRejected()
    {
        var act = () => storage.DeleteAsync("..\\secret.txt", CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}