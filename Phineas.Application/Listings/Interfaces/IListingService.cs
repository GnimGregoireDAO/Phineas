using Phineas.Application.Listings.DTOs;

namespace Phineas.Application.Listings.Interfaces;

public interface IListingService
{
    Task<ListingDraftResponse> GenerateAsync(GenerateListingRequest request, CancellationToken cancellationToken);
}