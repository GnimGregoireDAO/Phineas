using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleDescriptionTranslationRepository(PhineasDbContext dbContext)
    : IVehicleDescriptionTranslationRepository
{
    public Task<VehicleDescriptionTranslation?> GetAsync(
        Guid vehicleId,
        string language,
        CancellationToken cancellationToken) =>
        dbContext.Set<VehicleDescriptionTranslation>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                translation => translation.VehicleId == vehicleId && translation.Language == language,
                cancellationToken);

    public async Task SaveAsync(
        Guid vehicleId,
        string language,
        string sourceHash,
        string text,
        CancellationToken cancellationToken)
    {
        var set = dbContext.Set<VehicleDescriptionTranslation>();
        var existing = await set.SingleOrDefaultAsync(
            translation => translation.VehicleId == vehicleId && translation.Language == language,
            cancellationToken);

        if (existing is null)
        {
            set.Add(new VehicleDescriptionTranslation
            {
                VehicleId = vehicleId,
                Language = language,
                SourceHash = sourceHash,
                Text = text,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.SourceHash = sourceHash;
            existing.Text = text;
            existing.CreatedAt = DateTime.UtcNow;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            dbContext.ChangeTracker.Clear();
        }
    }
}