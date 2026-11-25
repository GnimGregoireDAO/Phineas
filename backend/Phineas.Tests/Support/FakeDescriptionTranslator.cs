using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Tests.Support;

internal sealed class FakeDescriptionTranslator : IDescriptionTranslator
{
    public bool IsEnabled { get; set; } = true;

    public Exception? Failure { get; set; }

    public List<(string Text, string Language)> Calls { get; } = [];

    public Task<string> TranslateAsync(string text, string language, CancellationToken cancellationToken)
    {
        Calls.Add((text, language));

        if (Failure is not null)
        {
            throw Failure;
        }

        return Task.FromResult($"[{language}] {text}");
    }
}