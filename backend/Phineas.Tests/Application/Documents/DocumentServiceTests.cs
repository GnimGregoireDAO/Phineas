using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Options;
using Phineas.Application.Documents.Services;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Tests.Application.Documents;

public sealed class DocumentServiceTests
{
    private static readonly byte[] PdfBytes = "%PDF-1.7\n%Phineas test\n"u8.ToArray();
    private static readonly string[] Director = [UserRoleNames.Director];
    private static readonly string[] Mechanic = [UserRoleNames.MechanicPreparer];

    private readonly Mock<IDocumentRepository> repository = new();
    private readonly Mock<IDocumentStorage> storage = new();
    private readonly Mock<IVehicleRepository> vehicles = new();
    private readonly Mock<IClientRepository> clients = new();
    private readonly DocumentStorageOptions options = new() { MaxFileSizeBytes = 1024 };
    private readonly Guid vehicleId = Guid.NewGuid();
    private readonly Guid actorUserId = Guid.NewGuid();

    public DocumentServiceTests()
    {
        vehicles
            .Setup(r => r.GetByIdAsync(vehicleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Vehicle { Make = "Honda", Model = "Civic", QrCode = "QR-TEST" });
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new string('a', 32));
    }

    [Fact]
    public async Task UploadAsync_WithoutParent_ThrowsAndStoresNothing()
    {
        var act = () => CreateService().UploadAsync(UploadRequest(PdfBytes, withParent: false), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentParentRequiredException>();
        storage.Verify(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadAsync_DeclaredLengthOverLimit_ThrowsTooLarge()
    {
        var act = () => CreateService().UploadAsync(UploadRequest(PdfBytes, declaredLength: 4096), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentTooLargeException>();
    }

    [Fact]
    public async Task UploadAsync_ActualContentOverLimit_ThrowsTooLargeEvenWhenLengthLies()
    {
        var bytes = PdfBytes.Concat(new byte[2048]).ToArray();

        var act = () => CreateService().UploadAsync(UploadRequest(bytes, declaredLength: 10), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentTooLargeException>();
        storage.Verify(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadAsync_PdfDeclaredAsPng_ThrowsUnsupported()
    {
        var act = () => CreateService().UploadAsync(UploadRequest(PdfBytes, "image/png"), CancellationToken.None);

        await act.Should().ThrowAsync<UnsupportedDocumentException>();
    }

    [Fact]
    public async Task UploadAsync_UnknownVehicle_ThrowsParentNotFound()
    {
        var request = UploadRequest(PdfBytes) with { VehicleId = Guid.NewGuid() };

        var act = () => CreateService().UploadAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<DocumentParentNotFoundException>();
    }

    [Fact]
    public async Task UploadAsync_StorageFails_SavesNoMetadata()
    {
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DocumentStorageException("The document could not be stored."));

        var act = () => CreateService().UploadAsync(UploadRequest(PdfBytes), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentStorageException>();
        repository.Verify(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UploadAsync_MetadataFails_RemovesStoredContent()
    {
        repository
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database unavailable"));

        var act = () => CreateService().UploadAsync(UploadRequest(PdfBytes), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        storage.Verify(s => s.DeleteAsync(new string('a', 32), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadAsync_ValidPdf_PersistsPdfDocumentWithSanitisedName()
    {
        Document? saved = null;
        repository
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .Callback<Document, CancellationToken>((document, _) => saved = document)
            .Returns(Task.CompletedTask);

        var response = await CreateService().UploadAsync(
            UploadRequest(PdfBytes, fileName: "..\\..\\dossiers\\contrat.pdf"),
            CancellationToken.None);

        saved.Should().BeOfType<PdfDocument>();
        saved!.FileName.Should().Be("contrat.pdf");
        saved.ContentType.Should().Be("application/pdf");
        saved.SizeBytes.Should().Be(PdfBytes.Length);
        saved.VehicleId.Should().Be(vehicleId);
        saved.StorageKey.Should().Be(new string('a', 32));
        response.Format.Should().Be("Pdf");
    }

    [Fact]
    public async Task OpenAsync_MechanicOnSensitiveDocument_IsDeniedAndNotLogged()
    {
        var document = SensitiveDocument();
        repository.Setup(r => r.GetByIdAsync(document.Id, It.IsAny<CancellationToken>())).ReturnsAsync(document);

        var act = () => CreateService().OpenAsync(document.Id, actorUserId, Mechanic, CancellationToken.None);

        await act.Should().ThrowAsync<DocumentAccessDeniedException>();
        repository.Verify(r => r.AddAccessLogAsync(It.IsAny<DocumentAccessLog>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.Verify(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OpenAsync_WritesAccessLogBeforeOpeningContent()
    {
        var document = SensitiveDocument();
        var calls = new List<string>();
        repository.Setup(r => r.GetByIdAsync(document.Id, It.IsAny<CancellationToken>())).ReturnsAsync(document);
        repository
            .Setup(r => r.AddAccessLogAsync(It.IsAny<DocumentAccessLog>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("log"))
            .Returns(Task.CompletedTask);
        storage
            .Setup(s => s.OpenReadAsync(document.StorageKey, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("open"))
            .ReturnsAsync(new MemoryStream(PdfBytes));

        var result = await CreateService().OpenAsync(document.Id, actorUserId, Director, CancellationToken.None);

        calls.Should().Equal("log", "open");
        result.ContentType.Should().Be("application/pdf");
        repository.Verify(r => r.AddAccessLogAsync(
            It.Is<DocumentAccessLog>(log =>
                log.DocumentId == document.Id
                && log.AccessedByUserId == actorUserId
                && log.Action == DocumentService.DownloadAction),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OpenAsync_AccessLogFails_ContentIsNotOpened()
    {
        var document = SensitiveDocument();
        repository.Setup(r => r.GetByIdAsync(document.Id, It.IsAny<CancellationToken>())).ReturnsAsync(document);
        repository
            .Setup(r => r.AddAccessLogAsync(It.IsAny<DocumentAccessLog>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit unavailable"));

        var act = () => CreateService().OpenAsync(document.Id, actorUserId, Director, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        storage.Verify(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListAsync_AsMechanic_ExcludesSensitiveDocuments()
    {
        repository
            .Setup(r => r.ListByParentAsync(It.IsAny<DocumentParent>(), It.IsAny<bool>(), It.IsAny<PageRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Document>([], 1, 20, 0));

        await CreateService().ListAsync(
            new DocumentParent(DocumentParentKind.Vehicle, vehicleId),
            Mechanic,
            new PageRequest(),
            CancellationToken.None);

        repository.Verify(r => r.ListByParentAsync(
            It.IsAny<DocumentParent>(), false, It.IsAny<PageRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_MarksDeletedThenRemovesContent_EvenWhenStorageFails()
    {
        var document = SensitiveDocument();
        repository.Setup(r => r.GetByIdAsync(document.Id, It.IsAny<CancellationToken>())).ReturnsAsync(document);
        storage
            .Setup(s => s.DeleteAsync(document.StorageKey, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DocumentStorageException("The document could not be deleted."));

        var act = () => CreateService().DeleteAsync(document.Id, actorUserId, CancellationToken.None);

        await act.Should().NotThrowAsync();
        repository.Verify(r => r.MarkDeletedAsync(
            document,
            It.Is<DocumentAccessLog>(log => log.Action == DocumentService.DeleteAction && log.AccessedByUserId == actorUserId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private DocumentService CreateService() =>
        new(repository.Object, storage.Object, vehicles.Object, clients.Object, options, NullLogger<DocumentService>.Instance);

    private UploadDocumentRequest UploadRequest(
        byte[] bytes,
        string contentType = "application/pdf",
        string fileName = "contrat.pdf",
        long? declaredLength = null,
        bool withParent = true) =>
        new(
            new MemoryStream(bytes),
            fileName,
            contentType,
            declaredLength ?? bytes.Length,
            null,
            withParent ? vehicleId : null,
            null,
            false);

    private PdfDocument SensitiveDocument() =>
        new()
        {
            FileName = "contrat.pdf",
            StorageKey = new string('b', 32),
            ContentType = "application/pdf",
            IsSensitive = true,
            VehicleId = vehicleId,
            UploadedAt = DateTime.UtcNow
        };
}