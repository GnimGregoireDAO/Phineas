namespace Phineas.Application.Vehicles.Interfaces;

public interface IDescriptionTranslator
{
    bool IsEnabled { get; }

    Task<string> TranslateAsync(string text, string language, CancellationToken cancellationToken);
}