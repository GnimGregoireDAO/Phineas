
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;
using Xunit;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class VehicleRepositoryTests(
    PostgresDatabaseFixture fixture)
{
    private static Vehicle CreateVehicle(
        string make = "Toyota",
        string model = "Corolla",
        string? vin = null,
        VehicleStatus status = VehicleStatus.Available)
    {
        return new Vehicle
        {
            Make = make,
            Model = model,
            Year = 2022,
            Mileage = 25000,
            Status = status,
            QrCode = Guid.NewGuid().ToString("N"),
            Vin = vin,
            Color = "Black",
            Description = "Test vehicle"
        };
    }

    private static async Task<PhineasDbContext> NewEmptyContextAsync(
        PostgresDatabaseFixture fixture)
    {
        var context = fixture.CreateContext();

        // La fixture est partagee par toute la collection « postgres » :
        // on repart d'une base vide pour ne pas dependre de l'ordre des tests.
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE transactions, documents, announcements, " +
            "vehicle_status_history, vehicles CASCADE;");

        return context;
    }

    [PostgresFact]
    public async Task AddAsync_ThenGetById_ReturnsVehicle()
    {
        var vehicle = CreateVehicle();

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);
            await repository.AddAsync(vehicle, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.GetByIdAsync(
                vehicle.Id, CancellationToken.None);

            result.Should().NotBeNull();
            result!.Make.Should().Be("Toyota");
            result.Model.Should().Be("Corolla");
            result.Color.Should().Be("Black");
        }
    }

    [PostgresFact]
    public async Task AddAsync_DuplicateVin_Throws()
    {
        var vin = Guid.NewGuid().ToString("N")[..17];

        var first = CreateVehicle(vin: vin);
        var second = CreateVehicle(vin: vin);

        await using (var context = fixture.CreateContext())
        {
            await new VehicleRepository(context)
                .AddAsync(first, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var action = async () =>
                await repository.AddAsync(second, CancellationToken.None);

            var exception = await action.Should()
                .ThrowAsync<DbUpdateException>();

            exception.Which.InnerException
                .Should().BeOfType<PostgresException>()
                .Which.SqlState.Should()
                .Be(PostgresErrorCodes.UniqueViolation);
        }
    }

    [PostgresFact]
    public async Task AddAsync_TwoNullVins_Succeeds()
    {
        var first = CreateVehicle();
        var second = CreateVehicle();

        await using var context = fixture.CreateContext();
        var repository = new VehicleRepository(context);

        await repository.AddAsync(first, CancellationToken.None);
        await repository.AddAsync(second, CancellationToken.None);

        var firstResult = await repository.GetByIdAsync(
            first.Id, CancellationToken.None);

        var secondResult = await repository.GetByIdAsync(
            second.Id, CancellationToken.None);

        firstResult.Should().NotBeNull();
        secondResult.Should().NotBeNull();
        firstResult!.Vin.Should().BeNull();
        secondResult!.Vin.Should().BeNull();
    }

    [PostgresFact]
    public async Task AddAsync_DuplicateQrCode_Throws()
    {
        var first = CreateVehicle();
        var second = CreateVehicle();

        second.QrCode = first.QrCode;

        await using (var context = fixture.CreateContext())
        {
            await new VehicleRepository(context)
                .AddAsync(first, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var action = async () =>
                await repository.AddAsync(second, CancellationToken.None);

            var exception = await action.Should()
                .ThrowAsync<DbUpdateException>();

            exception.Which.InnerException
                .Should().BeOfType<PostgresException>()
                .Which.SqlState.Should()
                .Be(PostgresErrorCodes.UniqueViolation);
        }
    }

    [PostgresFact]
    public async Task AddAsync_InvalidYear_ViolatesCheckConstraint()
    {
        var vehicle = CreateVehicle();
        vehicle.Year = 1800;

        await using var context = fixture.CreateContext();
        var repository = new VehicleRepository(context);

        var action = async () =>
            await repository.AddAsync(vehicle, CancellationToken.None);

        var exception = await action.Should()
            .ThrowAsync<DbUpdateException>();

        exception.Which.InnerException
            .Should().BeOfType<PostgresException>()
            .Which.SqlState.Should()
            .Be(PostgresErrorCodes.CheckViolation);
    }

    [PostgresFact]
    public async Task AddAsync_NegativeMileage_ViolatesCheckConstraint()
    {
        var vehicle = CreateVehicle();
        vehicle.Mileage = -100;

        await using var context = fixture.CreateContext();
        var repository = new VehicleRepository(context);

        var action = async () =>
            await repository.AddAsync(vehicle, CancellationToken.None);

        var exception = await action.Should()
            .ThrowAsync<DbUpdateException>();

        exception.Which.InnerException
            .Should().BeOfType<PostgresException>()
            .Which.SqlState.Should()
            .Be(PostgresErrorCodes.CheckViolation);
    }

    [PostgresFact]
    public async Task SearchAsync_FiltersByStatusAndText_ReturnsExpectedPage()
    {
        var vehicles = new[]
        {
            CreateVehicle("Toyota", "Corolla"),
            CreateVehicle("Toyota", "Camry"),
            CreateVehicle("Toyota", "RAV4"),
            CreateVehicle("Honda", "Civic"),
            CreateVehicle("Toyota", "Yaris", status: VehicleStatus.Sold)
        };

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            foreach (var vehicle in vehicles)
            {
                await repository.AddAsync(vehicle, CancellationToken.None);
            }
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var criteria = new VehicleSearchCriteria(
                Search: "Toyota",
                Status: VehicleStatus.Available,
                SortBy: "model",
                Descending: false,
                Page: new PageRequest(1, 2));

            var result = await repository.SearchAsync(
                criteria, CancellationToken.None);

            result.TotalCount.Should().Be(3);
            result.Items.Should().HaveCount(2);

            result.Items.Select(v => v.Model)
                .Should().Equal("Camry", "Corolla");
        }
    }

    [PostgresFact]
    public async Task SearchAsync_TextWithPercentSign_IsTreatedLiterally()
    {
        var withPercent = CreateVehicle("Test%Auto", "Model A");
        var withoutPercent = CreateVehicle("TestAuto", "Model B");

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(
                withPercent, CancellationToken.None);

            await repository.AddAsync(
                withoutPercent, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var criteria = new VehicleSearchCriteria(
                Search: "Test%",
                Status: null,
                SortBy: "make",
                Descending: false,
                Page: new PageRequest(1, 20));

            var result = await repository.SearchAsync(
                criteria, CancellationToken.None);

            result.Items.Should().ContainSingle(
                v => v.Id == withPercent.Id);

            result.Items.Should().NotContain(
                v => v.Id == withoutPercent.Id);
        }
    }
}
