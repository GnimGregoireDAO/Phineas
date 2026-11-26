namespace Phineas.Application.Listings.Exceptions;

public sealed class ListingProviderUnavailableException(Exception? innerException = null)
    : Exception("The listing generation service is unavailable.", innerException);