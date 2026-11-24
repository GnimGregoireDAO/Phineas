namespace Phineas.Application.Listings.Exceptions;

public sealed class ListingProviderRateLimitedException(TimeSpan? retryAfter = null)
    : Exception("The listing generation service is rate limited.")
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
}