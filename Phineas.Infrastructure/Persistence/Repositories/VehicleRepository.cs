using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleRepository(
    PhineasDbContext dbContext) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles.SingleOrDefaultAsync(
            v => v.Id == id,
            cancellationToken);

    /// <summary>Finds a vehicle by its human-readable spot label.</summary>
    public Task<Vehicle?> GetByCallNumberAsync(
        string callNumber,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                vehicle => vehicle.CallNumber == callNumber,
                cancellationToken);

    public Task<Vehicle?> GetByQrCodeAsync(
        string qrCode,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                v => v.QrCode == qrCode,
                cancellationToken);

    public Task<bool> VinExistsAsync(
        string vin,
        Guid? excludeVehicleId,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(
                v => v.Vin == vin &&
                     (!excludeVehicleId.HasValue ||
                      v.Id != excludeVehicleId.Value),
                cancellationToken);
    public async Task AddAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        await dbContext.Vehicles.AddAsync(
            vehicle,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        dbContext.Vehicles.Update(vehicle);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        dbContext.Vehicles.Remove(vehicle);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<Vehicle>> SearchAsync(
    VehicleSearchCriteria criteria,
    CancellationToken cancellationToken)
    {
        var query = dbContext.Vehicles.AsNoTracking();

        // Filtrer par statut
        if (criteria.Status.HasValue)
        {
            query = query.Where(v => v.Status == criteria.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Make))
        {
            var pattern = EscapeLikePattern(criteria.Make.Trim());
            query = query.Where(v => EF.Functions.ILike(v.Make, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Model))
        {
            var pattern = EscapeLikePattern(criteria.Model.Trim());
            query = query.Where(v => EF.Functions.ILike(v.Model, pattern, "\\"));
        }

        if (criteria.YearFrom.HasValue)
        {
            query = query.Where(v => v.Year >= criteria.YearFrom.Value);
        }

        if (criteria.YearTo.HasValue)
        {
            query = query.Where(v => v.Year <= criteria.YearTo.Value);
        }

        if (criteria.MileageFrom.HasValue)
        {
            query = query.Where(v => v.Mileage >= criteria.MileageFrom.Value);
        }

        if (criteria.MileageTo.HasValue)
        {
            query = query.Where(v => v.Mileage <= criteria.MileageTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Color))
        {
            var pattern = EscapeLikePattern(criteria.Color.Trim());
            query = query.Where(v => EF.Functions.ILike(v.Color ?? string.Empty, pattern, "\\"));
        }

        // Recherche textuelle : chaque terme doit correspondre (ET logique).
        // Les termes numériques visent l'année et le kilométrage.
        // `unaccent` replie les accents des deux côtés de la comparaison :
        // « temoin » trouve « témoin ». L'extension est créée par la migration
        // AddUnaccentExtensionForSearch (idempotente) puis garantie au démarrage.
        var search = criteria.Terms;

        if (!search.IsEmpty)
        {
            foreach (var term in search.TextTerms)
            {
                // Les DEUX côtés sont repliés : `unaccent` sur la colonne seul ne
                // replierait pas la saisie (« temoin » trouverait « témoin », mais
                // « témoin » tapé au clavier ne trouverait pas « temoin » en base).
                // Tout se construit en SQL : `Unaccent` n'accepte pas une valeur C#
                // constante (EF bascule alors en évaluation client et lève), donc le
                // motif brut est passé tel quel puis échappé dans la requête.
                var pattern = EscapeLikePattern(term);

                query = query.Where(v =>
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(v.Make),
                        EF.Functions.Unaccent(pattern),
                        "\\") ||
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(v.Model),
                        EF.Functions.Unaccent(pattern),
                        "\\") ||
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(v.Description ?? string.Empty),
                        EF.Functions.Unaccent(pattern),
                        "\\") ||
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(v.Vin ?? string.Empty),
                        EF.Functions.Unaccent(pattern),
                        "\\") ||
                    EF.Functions.ILike(
                        EF.Functions.Unaccent(v.QrCode),
                        EF.Functions.Unaccent(pattern),
                        "\\"));
            }

            foreach (var number in search.NumericTerms)
            {
                query = query.Where(v => v.Year == number || v.Mileage == number);
            }
        }

        // Filtre sur les défauts : un véhicule correspond s'il porte au moins un
        // défaut actif de cette catégorie / sévérité. Le texte libre reste
        // indépendant (ET logique entre les axes).
        if (criteria.DefectCategory.HasValue)
        {
            query = query.Where(vehicle =>
                dbContext.VehicleDefects.Any(defect =>
                    defect.VehicleId == vehicle.Id &&
                    defect.ResolvedAt == null &&
                    defect.Category == criteria.DefectCategory.Value));
        }

        if (criteria.DefectSeverity.HasValue)
        {
            query = query.Where(vehicle =>
                dbContext.VehicleDefects.Any(defect =>
                    defect.VehicleId == vehicle.Id &&
                    defect.ResolvedAt == null &&
                    defect.Severity == criteria.DefectSeverity.Value));
        }

        // Filtre par emplacement physique (site / zone)
        if (criteria.SiteId.HasValue)
        {
            query = query.Where(vehicle => vehicle.SiteId == criteria.SiteId.Value);
        }

        if (criteria.Zone.HasValue)
        {
            query = query.Where(vehicle => vehicle.Zone == criteria.Zone.Value);
        }

        // Tri
        var sortBy = criteria.SortBy?.ToLowerInvariant();

        IOrderedQueryable<Vehicle> ordered;

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            ordered = (sortBy, criteria.Descending) switch
            {
                ("model", false) => query.OrderBy(v => v.Model),
                ("model", true) => query.OrderByDescending(v => v.Model),

                ("year", false) => query.OrderBy(v => v.Year),
                ("year", true) => query.OrderByDescending(v => v.Year),

                ("mileage", false) => query.OrderBy(v => v.Mileage),
                ("mileage", true) => query.OrderByDescending(v => v.Mileage),

                ("status", false) => query.OrderBy(v => v.Status),
                ("status", true) => query.OrderByDescending(v => v.Status),

                ("make", true) => query.OrderByDescending(v => v.Make),

                _ => query.OrderBy(v => v.Make)
            };
        }
        else if (search.TextTerms.Count > 0)
        {
            // Pertinence par défaut : un terme qui nomme la marque ou le modèle
            // d'abord, au lieu du seul ordre alphabétique. Même repliement
            // d'accents que le filtre, pour rester cohérent.
            var lead = search.TextTerms[0];

            ordered = query.OrderByDescending(v =>
                EF.Functions.ILike(
                    EF.Functions.Unaccent(v.Make),
                    EF.Functions.Unaccent(lead),
                    "\\") ||
                EF.Functions.ILike(
                    EF.Functions.Unaccent(v.Model),
                    EF.Functions.Unaccent(lead),
                    "\\"));
        }
        else
        {
            ordered = query.OrderBy(v => v.Make);
        }

        // Ordre stable
        query = ordered
            .ThenBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ThenByDescending(v => v.Year)
            .ThenBy(v => v.Id);

        // Pagination
        var page = criteria.Page.Normalize();

        var totalCount = await query.CountAsync(cancellationToken);

        var vehicles = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Vehicle>(
            vehicles,
            page.Page,
            page.PageSize,
            totalCount);
    }

    /// <summary>
    /// Builds the SQL expression for one search term: <c>%term%</c> with the
    /// <c>LIKE</c> wildcards escaped, so a typed <c>%</c> or <c>_</c> stays literal.
    /// EF translates this local function call into the equivalent SQL.
    /// </summary>
    private static string EscapeLikePattern(string value) =>
        $"%{value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    public async Task<bool> HasDependentRecordsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        // Vérifier les historiques de statut
        if (await dbContext.VehicleStatusHistory
                .AnyAsync(h => h.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les transactions
        if (await dbContext.Transactions
                .AnyAsync(t => t.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les documents
        if (await dbContext.Documents
                .AnyAsync(d => d.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les annonces
        if (await dbContext.Announcements
                .AnyAsync(a => a.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les défauts
        if (await dbContext.VehicleDefects
                .AnyAsync(d => d.VehicleId == id, cancellationToken))
        {
            return true;
        }

        return false;
    }

}