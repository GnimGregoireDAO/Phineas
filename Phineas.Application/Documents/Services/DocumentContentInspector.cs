using Phineas.Application.Documents.Exceptions;

namespace Phineas.Application.Documents.Services;

public enum DetectedDocumentType
{
    Pdf,
    Jpeg,
    Png
}

public static class DocumentContentInspector
{
    public const int HeaderLength = 8;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static DetectedDocumentType Inspect(ReadOnlySpan<byte> header, string? declaredContentType)
    {
        var detected = Detect(header) ?? throw new UnsupportedDocumentException();

        if (!string.Equals(ContentTypeOf(detected), declaredContentType?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new UnsupportedDocumentException();
        }

        return detected;
    }

    public static DetectedDocumentType? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(PdfSignature))
        {
            return DetectedDocumentType.Pdf;
        }

        if (header.StartsWith(PngSignature))
        {
            return DetectedDocumentType.Png;
        }

        return header.StartsWith(JpegSignature) ? DetectedDocumentType.Jpeg : null;
    }

    public static string ContentTypeOf(DetectedDocumentType type) => type switch
    {
        DetectedDocumentType.Pdf => "application/pdf",
        DetectedDocumentType.Jpeg => "image/jpeg",
        DetectedDocumentType.Png => "image/png",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}