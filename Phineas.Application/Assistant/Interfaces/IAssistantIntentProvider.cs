using Phineas.Application.Assistant.DTOs;

namespace Phineas.Application.Assistant.Interfaces;

public interface IAssistantIntentProvider
{
    string ProviderName { get; }
    string ModelName { get; }

    Task<VehicleSearchIntent> InterpretAsync(
        string question,
        CancellationToken cancellationToken);
}
