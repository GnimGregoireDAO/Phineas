using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Application.Vehicles.Services;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Application.Vehicles;

public sealed class VehicleDescriptionServiceTests
{
    private const string Description = "Véhicule propre, un seul propriétaire.";

    private readonly Mock<IVehicleRepository> vehicles = new();
    private readonly Mock<IVehicleDescriptionTranslationRepository> translations = new();
    private readonly FakeDescriptionTranslator translator = new();
    private readonly Vehicle vehicle = new()
    {
        Make = "Honda",
        Model = "Civic",
        Year = 2022,
        QrCode = "QR-DESCRIPTION",
        Description = Description
    };

    public VehicleDescriptionServiceTests()
    {
        vehicles.Setup(r => r.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>())).ReturnsAsync(vehicle);
    }

    [Fact]
    public async Task GetAsync_TranslatesOnceAndCachesTheResult()
    {
        var response = await CreateService().GetAsync(vehicle.Id, "EN", CancellationToken.None);

        response.Should().Be(new VehicleDescriptionResponse(
            vehicle.Id,
            "en",
            $"[en] {Description}",
            DescriptionTranslationStatus.Translated));
        translations.Verify(r => r.SaveAsync(
            vehicle.Id,
            "en",
            VehicleDescriptionService.Hash(Description),
            $"[en] {Description}",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ServesTheCacheWhileTheDescriptionIsUnchanged()
    {
        Cache("en", VehicleDescriptionService.Hash(Description), "Clean vehicle, one owner.");

        var response = await CreateService().GetAsync(vehicle.Id, "en", CancellationToken.None);

        response.Text.Should().Be("Clean vehicle, one owner.");
        response.Status.Should().Be(DescriptionTranslationStatus.Translated);
        translator.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_TranslatesAgainWhenTheDescriptionChanged()
    {
        Cache("en", VehicleDescriptionService.Hash("Ancienne description"), "Old description");

        var response = await CreateService().GetAsync(vehicle.Id, "en", CancellationToken.None);

        response.Text.Should().Be($"[en] {Description}");
        translator.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task GetAsync_TranslatorDisabled_ReturnsTheOriginalWithoutSaving()
    {
        translator.IsEnabled = false;

        var response = await CreateService().GetAsync(vehicle.Id, "es", CancellationToken.None);

        response.Text.Should().Be(Description);
        response.Status.Should().Be(DescriptionTranslationStatus.Unavailable);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task GetAsync_ProviderFailure_ReturnsTheOriginal()
    {
        translator.Failure = new ListingProviderUnavailableException();

        var response = await CreateService().GetAsync(vehicle.Id, "en", CancellationToken.None);

        response.Text.Should().Be(Description);
        response.Status.Should().Be(DescriptionTranslationStatus.Unavailable);
        VerifyNothingSaved();
    }

    [Fact]
    public async Task GetAsync_NoDescription_DoesNotCallTheProvider()
    {
        vehicle.Description = null;

        var response = await CreateService().GetAsync(vehicle.Id, "en", CancellationToken.None);

        response.Text.Should().BeNull();
        response.Status.Should().Be(DescriptionTranslationStatus.Original);
        translator.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_UnsupportedLanguage_FallsBackToFrench()
    {
        var response = await CreateService().GetAsync(vehicle.Id, "de", CancellationToken.None);

        response.Language.Should().Be("fr");
        translator.Calls.Should().ContainSingle().Which.Language.Should().Be("fr");
    }

    [Fact]
    public async Task GetAsync_UnknownVehicle_ThrowsNotFound()
    {
        var act = () => CreateService().GetAsync(Guid.NewGuid(), "en", CancellationToken.None);

        await act.Should().ThrowAsync<VehicleNotFoundException>();
    }

    private void Cache(string language, string hash, string text) =>
        translations
            .Setup(r => r.GetAsync(vehicle.Id, language, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VehicleDescriptionTranslation
            {
                VehicleId = vehicle.Id,
                Language = language,
                SourceHash = hash,
                Text = text
            });

    private void VerifyNothingSaved() =>
        translations.Verify(r => r.SaveAsync(
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);

    private VehicleDescriptionService CreateService() =>
        new(vehicles.Object, translations.Object, translator, NullLogger<VehicleDescriptionService>.Instance);
}