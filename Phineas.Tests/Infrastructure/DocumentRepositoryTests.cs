using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class DocumentRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task AddAsync_ThenGetById_ReturnsSubtypeAndMetadata()
    {
        var vehicleId = await SeedVehicleAsync();
        var document = NewPdf(vehicleId, isSensitive: true);

        await using (var context = fixture.CreateContext())
        {
            await new DocumentRepository(context).AddAsync(document, CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var loaded = await new DocumentRepository(readContext).GetByIdAsync(document.Id, CancellationToken.None);

        loaded.Should().BeOfType<PdfDocument>();
        loaded!.ContentType.Should().Be("application/pdf");
        loaded.SizeBytes.Should().Be(1234);
        loaded.IsSensitive.Should().BeTrue();
    }

    [PostgresFact]
    public async Task ListByParentAsync_ExcludesDeletedAndOptionallySensitiveDocuments()
    {
        var vehicleId = await SeedVehicleAsync();
        var userId = await SeedUserAsync();
        var deleted = NewPdf(vehicleId, isSensitive: false);

        await using (var context = fixture.CreateContext())
        {
            var repository = new DocumentRepository(context);
            await repository.AddAsync(NewPdf(vehicleId, isSensitive: false), CancellationToken.None);
            await repository.AddAsync(NewPdf(vehicleId, isSensitive: true), CancellationToken.None);
            await repository.AddAsync(deleted, CancellationToken.None);
            await repository.MarkDeletedAsync(deleted, DeletionLog(deleted.Id, userId), CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var readRepository = new DocumentRepository(readContext);
        var parent = new DocumentParent(DocumentParentKind.Vehicle, vehicleId);

        var all = await readRepository.ListByParentAsync(parent, true, new PageRequest(), CancellationToken.None);
        var publicOnly = await readRepository.ListByParentAsync(parent, false, new PageRequest(), CancellationToken.None);

        all.TotalCount.Should().Be(2);
        publicOnly.TotalCount.Should().Be(1);
        publicOnly.Items.Should().OnlyContain(document => !document.IsSensitive);
    }

    [PostgresFact]
    public async Task MarkDeletedAsync_HidesDocumentAndKeepsAuditTrail()
    {
        var vehicleId = await SeedVehicleAsync();
        var userId = await SeedUserAsync();
        var document = NewPdf(vehicleId, isSensitive: true);

        await using (var context = fixture.CreateContext())
        {
            var repository = new DocumentRepository(context);
            await repository.AddAsync(document, CancellationToken.None);
            await repository.AddAccessLogAsync(
                new DocumentAccessLog
                {
                    DocumentId = document.Id,
                    AccessedByUserId = userId,
                    AccessedAt = DateTime.UtcNow,
                    Action = "Download"
                },
                CancellationToken.None);
            await repository.MarkDeletedAsync(document, DeletionLog(document.Id, userId), CancellationToken.None);
        }

        await using var readContext = fixture.CreateContext();
        var loaded = await new DocumentRepository(readContext).GetByIdAsync(document.Id, CancellationToken.None);
        var actions = await readContext.DocumentAccessLogs
            .Where(log => log.DocumentId == document.Id)
            .Select(log => log.Action)
            .ToListAsync();

        loaded.Should().BeNull();
        actions.Should().BeEquivalentTo("Download", "Delete");
    }

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var context = fixture.CreateContext();
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 1000,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N")
        };
        context.Vehicles.Add(vehicle);
        await context.SaveChangesAsync();

        return vehicle.Id;
    }

    private async Task<Guid> SeedUserAsync()
    {
        await using var context = fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N");
        var user = new AppUser
        {
            ClerkUserId = $"clerk_{suffix}",
            Email = $"user_{suffix}@test.local",
            DisplayName = "Test User"
        };
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();

        return user.Id;
    }

    private static PdfDocument NewPdf(Guid vehicleId, bool isSensitive) =>
        new()
        {
            FileName = "contrat.pdf",
            StorageKey = Guid.NewGuid().ToString("N"),
            ContentType = "application/pdf",
            SizeBytes = 1234,
            IsSensitive = isSensitive,
            UploadedAt = DateTime.UtcNow,
            VehicleId = vehicleId
        };

    private static DocumentAccessLog DeletionLog(Guid documentId, Guid userId) =>
        new()
        {
            DocumentId = documentId,
            AccessedByUserId = userId,
            AccessedAt = DateTime.UtcNow,
            Action = "Delete"
        };
}