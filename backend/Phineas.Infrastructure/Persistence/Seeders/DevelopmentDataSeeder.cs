using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence.Seeders;

internal sealed class DevelopmentDataSeeder(
    PhineasDbContext dbContext,
    IHostEnvironment environment) : IDevelopmentDataSeeder
{
    private const long SeedLockId = 784205319;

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


        if (await dbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == FirstVehicleId, cancellationToken))
        {
            return;
        }

        var ownerExists = await dbContext.AppUsers
            .AnyAsync(user => user.Id == ownerUserId, cancellationToken);

        if (!ownerExists)
        {
            throw new InvalidOperationException("Development fixtures require an existing application user.");
        }

        var createdAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var firstVehicle = new Vehicle
        {
            Id = FirstVehicleId,
            Make = "Honda",
            Model = "Civic",
            Year = 2024,
            Mileage = 12500,
            Status = VehicleStatus.Available,
            QrCode = "PHINEAS-SEED-VEHICLE-001"
        };
        var secondVehicle = new Vehicle
        {
            Id = SecondVehicleId,
            Make = "Toyota",
            Model = "Corolla",
            Year = 2023,
            Mileage = 21800,
            Status = VehicleStatus.Reserved,
            QrCode = "PHINEAS-SEED-VEHICLE-002"
        };
        var client = new Client
        {
            Id = ClientId,
            Name = "Alex Taylor",
            Email = "alex.taylor@example.test",
            Phone = "555-0100"
        };
        var directTransaction = new DirectTransaction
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
        };
        var financingTransaction = new FinancingTransaction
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
        };
        var pdfDocument = new PdfDocument
        {
            Id = PdfDocumentId,
            ClientId = ClientId,
            TransactionId = DirectTransactionId,
            FileName = "sample-contract.pdf",
            StorageKey = "development/sample-contract.pdf",
            IsSensitive = true,
            UploadedAt = createdAt,
            PageCount = 4
        };

        dbContext.AddRange(
            firstVehicle,
            secondVehicle,
            client,
            new Announcement
            {
                Id = AnnouncementId,
                VehicleId = FirstVehicleId,
                CreatedByUserId = ownerUserId,
                Title = "2024 Honda Civic",
                Description = "Development fixture for vehicle announcements.",
                Status = AnnouncementStatus.Draft,
                CreatedAt = createdAt
            },
            directTransaction,
            financingTransaction,
            new Installment
            {
                Id = InstallmentId,
                FinancingTransactionId = FinancingTransactionId,
                Number = 1,
                Amount = 750.00m,
                DueAt = createdAt.AddMonths(1)
            },
            pdfDocument,
            new ImageDocument
            {
                Id = ImageDocumentId,
                VehicleId = FirstVehicleId,
                FileName = "sample-vehicle.jpg",
                StorageKey = "development/sample-vehicle.jpg",
                IsSensitive = false,
                UploadedAt = createdAt,
                Width = 1600,
                Height = 1200
            },
            new VehicleStatusHistory
            {
                Id = StatusHistoryId,
                VehicleId = FirstVehicleId,
                ChangedByUserId = ownerUserId,
                PreviousStatus = VehicleStatus.InInspection,
                NewStatus = VehicleStatus.Available,
                ChangedAt = createdAt
            },
            new DocumentAccessLog
            {
                Id = AccessLogId,
                DocumentId = PdfDocumentId,
                AccessedByUserId = ownerUserId,
                AccessedAt = createdAt,
                Action = "Viewed"
            });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
