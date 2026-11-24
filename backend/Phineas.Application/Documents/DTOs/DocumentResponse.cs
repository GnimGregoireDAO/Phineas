namespace Phineas.Application.Documents.DTOs;

public sealed record DocumentResponse(
    Guid Id,
    string FileName,
    string Format,
    string ContentType,
    long SizeBytes,
    bool IsSensitive,
    DateTimeOffset UploadedAt,
    Guid? ClientId,
    Guid? VehicleId,
    Guid? TransactionId);