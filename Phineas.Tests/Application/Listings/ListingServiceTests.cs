using System.Text.Json;
using FluentAssertions;
using Moq;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Listings.Services;
using Phineas.Application.Listings.Validators;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Application.Listings;

public sealed class ListingServiceTests
{
    private readonly Mock<IVehicleRepository> vehicles = new();
    private readonly FakeListingGenerator generator = new();
    private readonly Vehicle vehicle = new()
    {
        Make = "Honda",
        Model = "Civic",
        Year = 2022,
        Mileage = 18500,
        Vin = "2HGFE2F59NH512347",
        Color = "Gris",
        Description = "Un seul propriétaire.",
        QrCode = "A1B2C3D4E5F60718293A4B5C6D7E8F90"
    };

    public ListingServiceTests()
    {
        vehicles
            .Setup(r => r.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
    }

    [Fact]
    public async Task GenerateAsync_ReturnsReviewableDraftInFrenchByDefault()
    {
        generator.Responder = _ => new ListingDraft("Honda Civic 2022", "Berline fiable et économique.");

        var response = await CreateService().GenerateAsync(
            new GenerateListingRequest(vehicle.Id, null, null),
            CancellationToken.None);

        response.VehicleId.Should().Be(vehicle.Id);
        response.Title.Should().Be("Honda Civic 2022");
        response.Language.Should().Be("fr");
        response.RequiresHumanReview.Should().BeTrue();
    }

    [Fact]
    public async Task GenerateAsync_PromptNeverContainsVinOrQrCode()
    {
        await CreateService().GenerateAsync(
            new GenerateListingRequest(vehicle.Id, " dynamique ", "EN"),
            CancellationToken.None);

        var prompt = generator.LastPrompt!;
        var serialized = JsonSerializer.Serialize(prompt);

        serialized.Should().NotContain(vehicle.Vin!).And.NotContain(vehicle.QrCode);
        prompt.Make.Should().Be("Honda");
        prompt.Language.Should().Be("en");
        prompt.Tone.Should().Be("dynamique");
    }

    [Fact]
    public async Task GenerateAsync_ProviderFailure_PropagatesAndWritesNothing()
    {
        generator.Failure = new ListingProviderUnavailableException();

        var act = () => CreateService().GenerateAsync(
            new GenerateListingRequest(vehicle.Id, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
        vehicles.Verify(r => r.UpdateAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
        vehicles.Verify(r => r.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
        vehicles.Verify(r => r.DeleteAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GenerateAsync_UnknownVehicle_ThrowsWithoutCallingProvider()
    {
        var act = () => CreateService().GenerateAsync(
            new GenerateListingRequest(Guid.NewGuid(), null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListingVehicleNotFoundException>();
        generator.LastPrompt.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_UnsupportedLanguage_ThrowsValidationError()
    {
        var act = () => CreateService().GenerateAsync(
            new GenerateListingRequest(vehicle.Id, null, "de"),
            CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Should().ContainKey("language");
    }

    private ListingService CreateService() =>
        new(vehicles.Object, generator, new GenerateListingRequestValidator());
}