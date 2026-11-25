using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Documents.Contracts;

/// <summary>Multipart form used to upload a document.</summary>
public sealed class DocumentUploadForm
{
    /// <summary>PDF, JPEG or PNG file.</summary>
    [Required]
    public IFormFile? File { get; set; }

    /// <summary>Client the document belongs to.</summary>
    public Guid? ClientId { get; set; }

    /// <summary>Vehicle the document belongs to.</summary>
    public Guid? VehicleId { get; set; }

    /// <summary>Transaction the document belongs to.</summary>
    public Guid? TransactionId { get; set; }

    /// <summary>Marks a financial or personal document that Mechanic/Preparer cannot read.</summary>
    public bool IsSensitive { get; set; }
}