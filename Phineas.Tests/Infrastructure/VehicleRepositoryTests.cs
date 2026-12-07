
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
            "vehicle_status_history, vehicle_defects, vehicles CASCADE;");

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

    [PostgresFact]
    public async Task SearchAsync_MultiWordSearch_RequiresEveryTerm()
    {
        var match = CreateVehicle("Honda", "Civic");
        match.Description = "témoin moteur allumé";
        var partial = CreateVehicle("Honda", "Accord");
        partial.Description = "témoin abs uniquement";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(match, CancellationToken.None);
            await repository.AddAsync(partial, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "civic temoin",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.TotalCount.Should().Be(1);
            result.Items.Should().ContainSingle(v => v.Id == match.Id);
        }
    }

    [PostgresFact]
    public async Task SearchAsync_MultiWordWithAccentedQuery_MatchesUnaccentedData()
    {
        // Symétrie inverse : des données sans accent sur le terme cherché,
        // une saisie avec accent.
        var match = CreateVehicle("Honda", "Civic");
        match.Description = "temoin abs allumé";
        var other = CreateVehicle("Honda", "Accord");
        other.Description = "rien à signaler";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(match, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "témoin",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Should().ContainSingle(v => v.Id == match.Id);
        }
    }

    [PostgresFact]
    public async Task SearchAsync_IncludesDescription()
    {
        var described = CreateVehicle("Hyundai", "Elantra");
        described.Description = "grincement frein avant";
        var other = CreateVehicle("Kia", "Forte");
        other.Description = "rien à signaler";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(described, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "grincement",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Should().ContainSingle(v => v.Id == described.Id);
        }
    }

    [PostgresFact]
    public async Task SearchAsync_NumericTerm_MatchesYearOrMileage()
    {
        var byYear = CreateVehicle("Mazda", "Mazda3");
        var byMileage = CreateVehicle("Nissan", "Sentra");
        byMileage.Mileage = 150000;
        var other = CreateVehicle("Ford", "Focus");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(byYear, CancellationToken.None);
            await repository.AddAsync(byMileage, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var byYearResult = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "2022",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            byYearResult.Items.Should().ContainSingle(v => v.Id == byYear.Id);

            var byMileageResult = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "150000",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            byMileageResult.Items.Should().ContainSingle(v => v.Id == byMileage.Id);
        }
    }

    [PostgresFact]
    public async Task SearchAsync_DefaultOrderRanksMakeOrModelMatchFirst()
    {
        var named = CreateVehicle("Toyota", "Civic");
        var mentioned = CreateVehicle("Honda", "Accord");
        mentioned.Description = "ancienne civic";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(named, CancellationToken.None);
            await repository.AddAsync(mentioned, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "civic",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Should().HaveCount(2);
            result.Items[0].Id.Should().Be(named.Id);
        }
    }

    [PostgresFact]
    public async Task SearchAsync_FoldsAccentsOnDescription()
    {
        var accented = CreateVehicle("Honda", "Civic");
        accented.Description = "témoin moteur allumé";
        var other = CreateVehicle("Toyota", "Corolla");
        other.Description = "rien à signaler";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(accented, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            // Un mécanicien tape « temoin » au clavier : les accents ne sont pas
            // exigés par la recherche.
            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "temoin",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Should().ContainSingle(v => v.Id == accented.Id);
        }
    }

    [Theory]
    [InlineData("HONDA")]
    [InlineData("honda")]
    public async Task SearchAsync_IsCaseInsensitive(string term)
    {
        var match = CreateVehicle("Honda", "Civic");
        var other = CreateVehicle("Toyota", "Corolla");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(match, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var result = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: term,
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            result.Items.Should().ContainSingle(v => v.Id == match.Id);
        }
    }

    [Fact]
    public async Task SearchAsync_TermsWithPercentSignAndUnderscore_StayLiteral()
    {
        var withWildcards = CreateVehicle("Mazda", "CX_5");
        withWildcards.Description = "100% vérifié";
        var other = CreateVehicle("Mazda", "CX5");
        other.Description = "rien à signaler";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(withWildcards, CancellationToken.None);
            await repository.AddAsync(other, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            var underscoreResult = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "CX_5",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            // « CX_5 » ne doit pas être lu comme « CX?5 » : seul CX_5 répond.
            underscoreResult.Items.Should().ContainSingle(v => v.Id == withWildcards.Id);

            var percentResult = await repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: "100%",
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            percentResult.Items.Should().ContainSingle(v => v.Id == withWildcards.Id);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("é@#¨'%_%\\_  ")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" +
               "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" +
               "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task SearchAsync_DoesNotThrowOnHostileInput(string term)
    {
        var match = CreateVehicle("Honda", "Civic");

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);

            await repository.AddAsync(match, CancellationToken.None);
        }

        await using (var context = fixture.CreateContext())
        {
            var repository = new VehicleRepository(context);

            Func<Task> act = () => repository.SearchAsync(
                new VehicleSearchCriteria(
                    Search: term,
                    Status: null,
                    SortBy: null,
                    Descending: false,
                    Page: new PageRequest(1, 20)),
                CancellationToken.None);

            await act.Should().NotThrowAsync();
        }
    }

    [PostgresFact]
    public async Task SearchAsync_AssistantFilters_AreCombinedAndPagedThroughTheExistingQuery()
    {
        var match = CreateVehicle("Honda", "Civic");
        match.Year = 2021;
        match.Mileage = 32_000;
        match.Color = "Dark red";
        var outsideRange = CreateVehicle("Honda", "Civic");
        outsideRange.Year = 2018;
        outsideRange.Color = "Red";

        await using (var context = await NewEmptyContextAsync(fixture))
        {
            var repository = new VehicleRepository(context);
            await repository.AddAsync(match, CancellationToken.None);
            await repository.AddAsync(outsideRange, CancellationToken.None);
        }

        await using var searchContext = fixture.CreateContext();
        var results = await new VehicleRepository(searchContext).SearchAsync(
            new VehicleSearchCriteria(
                Search: null,
                Status: VehicleStatus.Available,
                SortBy: "year",
                Descending: false,
                Page: new PageRequest(1, 1),
                Make: "Honda",
                Model: "Civic",
                YearFrom: 2020,
                YearTo: 2022,
                MileageFrom: 30_000,
                MileageTo: 35_000,
                Color: "red"),
            CancellationToken.None);

        results.TotalCount.Should().Be(1);
        results.Items.Should().ContainSingle().Which.Id.Should().Be(match.Id);
    }
}
