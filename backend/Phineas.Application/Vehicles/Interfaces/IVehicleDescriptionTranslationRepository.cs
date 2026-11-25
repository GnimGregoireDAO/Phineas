using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleDescriptionTranslationRepository
{
    Task<VehicleDescriptionTranslation?> GetAsync(Guid vehicleId, string language, CancellationToken cancellationToken);

    Task SaveAsync(Guid vehicleId, string language, string sourceHash, string text, CancellationToken cancellationToken);
}