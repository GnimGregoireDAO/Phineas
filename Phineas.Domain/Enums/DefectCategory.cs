namespace Phineas.Domain.Enums;

/// <summary>
/// Controlled axis used to classify a vehicle defect. A mechanic does not always
/// know the exact word written in the free-text description, so the category is
/// filterable without guessing the wording.
/// </summary>
public enum DefectCategory
{
    Engine,
    Brakes,
    Electrical,
    Transmission,
    Body,
    Tires,
    AirConditioning,
    Safety,
    Other
}
