namespace Phineas.Domain.Entities;

public class VehicleDescriptionTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public required string Language { get; set; }
    public required string SourceHash { get; set; }
    public required string Text { get; set; }
    public DateTime CreatedAt { get; set; }
    public Vehicle? Vehicle { get; set; }
}