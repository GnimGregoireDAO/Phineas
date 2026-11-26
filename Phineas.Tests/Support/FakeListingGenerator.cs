using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Interfaces;

namespace Phineas.Tests.Support;

internal sealed class FakeListingGenerator : IListingGenerator
{
    public ListingPrompt? LastPrompt { get; private set; }

    public Exception? Failure { get; set; }

    public Func<ListingPrompt, ListingDraft> Responder { get; set; } =
        prompt => new ListingDraft($"{prompt.Year} {prompt.Make} {prompt.Model}", "Description générée pour les tests.");

    public Task<ListingDraft> GenerateAsync(ListingPrompt prompt, CancellationToken cancellationToken)
    {
        LastPrompt = prompt;

        return Failure is null
            ? Task.FromResult(Responder(prompt))
            : Task.FromException<ListingDraft>(Failure);
    }
}