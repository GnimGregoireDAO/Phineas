namespace Phineas.Application.Documents.DTOs;

public sealed record UploadDocumentRequest(
    Stream Content,
    string FileName,
    string ContentType,
    long Length,
    Guid? ClientId,
    Guid? VehicleId,
    Guid? TransactionId,
    bool IsSensitive);