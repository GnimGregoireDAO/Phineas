namespace Phineas.Application.Listings.Exceptions;

public sealed class ListingProviderInvalidResponseException(Exception? innerException = null)
    : Exception("The listing generation service returned an invalid response.", innerException);