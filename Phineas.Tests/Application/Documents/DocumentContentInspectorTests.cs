using FluentAssertions;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Services;

namespace Phineas.Tests.Application.Documents;

public sealed class DocumentContentInspectorTests
{
    private static readonly byte[] Pdf = "%PDF-1.7\n"u8.ToArray();
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static TheoryData<byte[], string, DetectedDocumentType> ValidFiles => new()
    {
        { Pdf, "application/pdf", DetectedDocumentType.Pdf },
        { Jpeg, "image/jpeg", DetectedDocumentType.Jpeg },
        { Png, "IMAGE/PNG", DetectedDocumentType.Png }
    };

    [Theory]
    [MemberData(nameof(ValidFiles))]
    public void Inspect_MatchingSignature_ReturnsType(byte[] header, string declared, DetectedDocumentType expected)
    {
        DocumentContentInspector.Inspect(header, declared).Should().Be(expected);
    }

    [Fact]
    public void Inspect_PdfDeclaredAsPng_IsRejected()
    {
        var act = () => DocumentContentInspector.Inspect(Pdf, "image/png");

        act.Should().Throw<UnsupportedDocumentException>();
    }

    [Fact]
    public void Inspect_EmptyContent_IsRejected()
    {
        var act = () => DocumentContentInspector.Inspect([], "application/pdf");

        act.Should().Throw<UnsupportedDocumentException>();
    }

    [Fact]
    public void Inspect_PlainText_IsRejected()
    {
        var act = () => DocumentContentInspector.Inspect("Bonjour"u8.ToArray(), "application/pdf");

        act.Should().Throw<UnsupportedDocumentException>();
    }
}