using Phineas.Application.Listings.DTOs;

namespace Phineas.Application.Listings.Interfaces;

public interface IListingGenerator
{
    Task<ListingDraft> GenerateAsync(ListingPrompt prompt, CancellationToken cancellationToken);
}