namespace Phineas.Application.Listings.DTOs;

public sealed record ListingDraftResponse(Guid VehicleId, string Title, string Description, string Language)
{
    public bool RequiresHumanReview => true;
}