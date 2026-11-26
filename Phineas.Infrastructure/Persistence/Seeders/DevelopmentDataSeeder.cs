using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Infrastructure.Persistence.Seeders;

internal sealed class DevelopmentDataSeeder(
    PhineasDbContext dbContext,
    IHostEnvironment environment) : IDevelopmentDataSeeder
{
    private const long SeedLockId = 784205319;

    // Same fixed id as the migration that creates the default dealership.
    private static readonly Guid DefaultSiteId = Guid.Parse("3f2b8a10-9c4d-4e6f-8a2b-1d5c7e9f0a11");

    private const int DevelopmentVehicleCount = 100;

    private static readonly Guid FirstVehicleId = Guid.Parse("cf835658-654c-4bfb-904b-22a2c4b85231");
    private static readonly Guid SecondVehicleId = Guid.Parse("c2290a94-34b9-481e-b782-05e83325ca0d");
    private static readonly Guid ClientId = Guid.Parse("6af78d91-793a-460b-96bf-98f6fb204823");
    private static readonly Guid AnnouncementId = Guid.Parse("8a1097b7-c6f6-4ced-a1a5-e196179e9e06");
    private static readonly Guid DirectTransactionId = Guid.Parse("31f3a15e-c14d-407a-8e8b-5f9e40c99c6a");
    private static readonly Guid FinancingTransactionId = Guid.Parse("a56e6f1d-667d-4bf4-8f51-9e6fa743c992");
    private static readonly Guid InstallmentId = Guid.Parse("59e9f93f-e82d-44d5-b433-72e951c54b02");
    private static readonly Guid PdfDocumentId = Guid.Parse("84f673c4-e04a-4da0-aed3-6e77ec0d8ab5");
    private static readonly Guid ImageDocumentId = Guid.Parse("770d20d5-335e-40c7-9e5a-4c3aa772a320");
    private static readonly Guid StatusHistoryId = Guid.Parse("a96c5705-a25c-4fb8-936e-cc0e92fcaa88");
    private static readonly Guid AccessLogId = Guid.Parse("92251115-2361-470d-870f-36727914c6b1");

    private static readonly string[] ShowcaseQrCodes =
        ["PHINEAS-SEED-VEHICLE-001", "PHINEAS-SEED-VEHICLE-002"];

    private static readonly (string Make, string Model)[] Catalogue =
    [
        ("Honda", "Civic"),
        ("Honda", "Accord"),
        ("Honda", "CR-V"),
        ("Toyota", "Corolla"),
        ("Toyota", "Camry"),
        ("Toyota", "RAV4"),
        ("Toyota", "Yaris"),
        ("Hyundai", "Elantra"),
        ("Hyundai", "Tucson"),
        ("Kia", "Forte"),
        ("Kia", "Sportage"),
        ("Mazda", "Mazda3"),
        ("Mazda", "CX-5"),
        ("Nissan", "Sentra"),
        ("Nissan", "Rogue"),
        ("Volkswagen", "Golf"),
        ("Volkswagen", "Jetta"),
        ("Volkswagen", "Tiguan"),
        ("Subaru", "Impreza"),
        ("Subaru", "Outback")
    ];

    private static readonly string[] Colors = ["Black", "White", "Silver", "Grey", "Blue", "Red"];

    public async Task SeedAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(@lockId)",
            [new NpgsqlParameter("lockId", SeedLockId)],
            cancellationToken);

        var ownerExists = await dbContext.AppUsers
            .AnyAsync(user => user.Id == ownerUserId, cancellationToken);

        if (!ownerExists)
        {
            throw new InvalidOperationException("Development fixtures require an existing application user.");
        }

        // Each group is idempotent on its own keys: a partially seeded database is
        // completed rather than skipped, and a re-run duplicates nothing.
        await SeedShowcaseVehiclesAsync(cancellationToken);
        await SeedClientFixturesAsync(ownerUserId, cancellationToken);
        await SeedShowcaseHistoryAsync(ownerUserId, cancellationToken);
        await SeedFleetAsync(ownerUserId, cancellationToken);
        await ReconcileReferenceDataAsync(cancellationToken);
        await ReconcileSitesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Every seeded vehicle is attached to the reference vocabulary, and the usage
    /// counters reflect reality. Runs last so a partial repair also gets fixed.
    /// </summary>
    private async Task ReconcileReferenceDataAsync(CancellationToken cancellationToken)
    {
        var unassigned = await dbContext.Vehicles
            .Where(vehicle => vehicle.MakeId == null || vehicle.ModelId == null)
            .ToListAsync(cancellationToken);

        foreach (var vehicle in unassigned)
        {
            var makeKey = ReferenceNameRules.NormalizeKey(vehicle.Make);
            var make = await dbContext.VehicleMakes.FirstOrDefaultAsync(
                entry => entry.NormalizedName == makeKey,
                cancellationToken);

            if (make is null)
            {
                make = new VehicleMake
                {
                    Name = ReferenceNameRules.Normalize(vehicle.Make),
                    NormalizedName = makeKey,
                    Source = ReferenceSource.System,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.Add(make);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var modelKey = ReferenceNameRules.NormalizeKey(vehicle.Model);
            var model = await dbContext.VehicleModels.FirstOrDefaultAsync(
                entry => entry.MakeId == make.Id && entry.NormalizedName == modelKey,
                cancellationToken);

            if (model is null)
            {
                model = new VehicleModel
                {
                    MakeId = make.Id,
                    Name = ReferenceNameRules.Normalize(vehicle.Model),
                    NormalizedName = modelKey,
                    Source = ReferenceSource.System,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.Add(model);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            // The canonical label comes from the reference, not from the fixture.
            vehicle.Make = make.Name;
            vehicle.Model = model.Name;
            vehicle.MakeId = make.Id;
            vehicle.ModelId = model.Id;
        }

        var makes = await dbContext.VehicleMakes.ToListAsync(cancellationToken);
        foreach (var make in makes)
        {
            make.UsedCount = await dbContext.Vehicles
                .CountAsync(vehicle => vehicle.MakeId == make.Id, cancellationToken);
        }

        var models = await dbContext.VehicleModels.ToListAsync(cancellationToken);
        foreach (var model in models)
        {
            model.UsedCount = await dbContext.Vehicles
                .CountAsync(vehicle => vehicle.ModelId == model.Id, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Guarantees the default dealership exists and that every vehicle belongs to a
    /// site: the location workflow cannot start from an orphan row.
    /// </summary>
    private async Task ReconcileSitesAsync(CancellationToken cancellationToken)
    {
        var site = await dbContext.Sites.FirstOrDefaultAsync(
            entry => entry.Id == DefaultSiteId,
            cancellationToken);

        if (site is null)
        {
            site = new Site
            {
                Id = DefaultSiteId,
                Code = "MTL",
                Name = "Montréal - Principal",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.Add(site);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var vehicle in await dbContext.Vehicles
                     .Where(entry => entry.SiteId == null)
                     .ToListAsync(cancellationToken))
        {
            vehicle.SiteId = site.Id;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedShowcaseVehiclesAsync(CancellationToken cancellationToken)
    {
        // Each showcase vehicle is checked on its own: losing one must not hide
        // the other from the repair.
        if (!await dbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == FirstVehicleId, cancellationToken))
        {
            dbContext.Add(new Vehicle
            {
                Id = FirstVehicleId,
                Make = "Honda",
                Model = "Civic",
                Year = 2024,
                Mileage = 12500,
                Status = VehicleStatus.Available,
                QrCode = ShowcaseQrCodes[0]
            });
        }

        if (!await dbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == SecondVehicleId, cancellationToken))
        {
            dbContext.Add(new Vehicle
            {
                Id = SecondVehicleId,
                Make = "Toyota",
                Model = "Corolla",
                Year = 2023,
                Mileage = 21800,
                Status = VehicleStatus.Reserved,
                QrCode = ShowcaseQrCodes[1]
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedClientFixturesAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        if (await dbContext.Clients.AnyAsync(client => client.Id == ClientId, cancellationToken))
        {
            return;
        }

        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        dbContext.Add(new Client
        {
            Id = ClientId,
            Name = "Alex Taylor",
            Email = "alex.taylor@example.test",
            Phone = "555-0100"
        });
        dbContext.Add(new DirectTransaction
        {
            Id = DirectTransactionId,
            ClientId = ClientId,
            VehicleId = FirstVehicleId,
            CreatedByUserId = ownerUserId,
            DecidedByUserId = ownerUserId,
            TotalAmount = 25999.00m,
            Status = TransactionStatus.Approved,
            CreatedAt = createdAt,
            DecisionAt = createdAt.AddDays(1),
            PaymentMethod = "Card",
            PaidAt = createdAt.AddDays(1)
        });
        dbContext.Add(new FinancingTransaction
        {
            Id = FinancingTransactionId,
            ClientId = ClientId,
            VehicleId = SecondVehicleId,
            CreatedByUserId = ownerUserId,
            TotalAmount = 28999.00m,
            Status = TransactionStatus.Pending,
            CreatedAt = createdAt,
            DownPayment = 5000.00m,
            TermMonths = 36,
            InterestRate = 5.2500m,
            Lender = "Example Finance"
        });
        dbContext.Add(new Installment
        {
            Id = InstallmentId,
            FinancingTransactionId = FinancingTransactionId,
            Number = 1,
            Amount = 750.00m,
            DueAt = createdAt.AddMonths(1)
        });
        dbContext.Add(new PdfDocument
        {
            Id = PdfDocumentId,
            ClientId = ClientId,
            TransactionId = DirectTransactionId,
            FileName = "sample-contract.pdf",
            StorageKey = "development/sample-contract.pdf",
            IsSensitive = true,
            UploadedAt = createdAt,
            PageCount = 4
        });
        dbContext.Add(new ImageDocument
        {
            Id = ImageDocumentId,
            VehicleId = FirstVehicleId,
            FileName = "sample-vehicle.jpg",
            StorageKey = "development/sample-vehicle.jpg",
            IsSensitive = false,
            UploadedAt = createdAt,
            Width = 1600,
            Height = 1200
        });
        dbContext.Add(new Announcement
        {
            Id = AnnouncementId,
            VehicleId = FirstVehicleId,
            CreatedByUserId = ownerUserId,
            Title = "2024 Honda Civic",
            Description = "Development fixture for vehicle announcements.",
            Status = AnnouncementStatus.Draft,
            CreatedAt = createdAt
        });
        dbContext.Add(new DocumentAccessLog
        {
            Id = AccessLogId,
            DocumentId = PdfDocumentId,
            AccessedByUserId = ownerUserId,
            AccessedAt = createdAt,
            Action = "Viewed"
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedShowcaseHistoryAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        if (await dbContext.VehicleStatusHistory.AnyAsync(
                history => history.Id == StatusHistoryId,
                cancellationToken))
        {
            return;
        }

        dbContext.Add(new VehicleStatusHistory
        {
            Id = StatusHistoryId,
            VehicleId = FirstVehicleId,
            ChangedByUserId = ownerUserId,
            PreviousStatus = VehicleStatus.InInspection,
            NewStatus = VehicleStatus.Available,
            ChangedAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedFleetAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var fleet = BuildFleet(ownerUserId, createdAt);

        // Fleet rows have generated ids, so idempotency rests on their stable QR
        // codes: only the missing ones are inserted, with their matching history.
        var presentQrCodes = (await dbContext.Vehicles
                .AsNoTracking()
                .Where(vehicle => vehicle.QrCode.StartsWith("PHINEAS-SEED-FLEET-"))
                .Select(vehicle => vehicle.QrCode)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var missingIndexes = Enumerable.Range(0, fleet.Vehicles.Count)
            .Where(index => !presentQrCodes.Contains(fleet.Vehicles[index].QrCode))
            .ToArray();

        var fleetVehicleIds = fleet.Vehicles.Select(vehicle => vehicle.Id).ToArray();
        var presentHistoryVehicleIds = (await dbContext.VehicleStatusHistory
                .AsNoTracking()
                .Where(history => fleetVehicleIds.Contains(history.VehicleId))
                .Select(history => history.VehicleId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        foreach (var index in missingIndexes)
        {
            dbContext.Add(fleet.Vehicles[index]);
        }

        foreach (var history in fleet.History)
        {
            if (!presentHistoryVehicleIds.Contains(history.VehicleId))
            {
                dbContext.Add(history);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Fleet BuildFleet(Guid ownerUserId, DateTime createdAt)
    {
        var vehicles = new List<Vehicle>();
        var history = new List<VehicleStatusHistory>();

        for (var index = 0; index < DevelopmentVehicleCount; index++)
        {
            var (make, model) = Catalogue[index % Catalogue.Length];
            var year = 2019 + (index % 7);
            var status = (VehicleStatus)(index % 5);
            var vehicleId = FleetVehicleId(index);
            var arrivedAt = createdAt.AddDays(index);

            vehicles.Add(new Vehicle
            {
                Id = vehicleId,
                Make = make,
                Model = model,
                Year = year,
                Mileage = 5000 + (index * 1375),
                Status = status,
                Vin = BuildVin(index),
                Color = Colors[index % Colors.Length],
                Description = $"{year} {make} {model} - development fixture.",
                QrCode = $"PHINEAS-SEED-FLEET-{index + 1:D3}"
            });

            history.Add(new VehicleStatusHistory
            {
                VehicleId = vehicleId,
                ChangedByUserId = ownerUserId,
                PreviousStatus = VehicleStatus.InInspection,
                NewStatus = status,
                ChangedAt = arrivedAt,
                Note = $"Fixture row {index + 1}."
            });
        }

        return new Fleet(vehicles, history);
    }

    private static string BuildVin(int index)
    {
        // Valid VIN alphabet: no I, O or Q. Keep it deterministic and unique per row.
        const string alphabet = "ABCDEFGHJKLMNPRSTUVWXYZ0123456789";
        var digits = (index + 1).ToString("D17");

        return new string(digits.Select(character => char.IsDigit(character)
            ? character
            : alphabet[character % alphabet.Length]).ToArray());
    }

    // Stable per-row identifier so a repair inserts rows that match the ones an
    // interrupted run already committed, instead of colliding with them.
    private static Guid FleetVehicleId(int index)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes($"PHINEAS-SEED-FLEET-{index + 1:D3}"));
        var normalized = bytes[..16];

        return new Guid(normalized);
    }

    private sealed record Fleet(
        IReadOnlyList<Vehicle> Vehicles,
        IReadOnlyList<VehicleStatusHistory> History);
}
