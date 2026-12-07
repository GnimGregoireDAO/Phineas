using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Phineas.Application.Assistant.DTOs;
using Phineas.Application.Assistant.Exceptions;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Application.Assistant.Services;

internal sealed class AssistantSearchService(
    AssistantSearchOptions options,
    IAssistantIntentProvider intentProvider,
    IAssistantAuditRepository auditRepository,
    IVehicleService vehicleService) : IAssistantSearchService
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AssistantSearchResponse> SearchAsync(
        Guid actorUserId,
        IReadOnlyCollection<string> roles,
        AssistantSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsAvailable())
        {
            throw new AssistantUnavailableException();
        }

        if (actorUserId == Guid.Empty)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["user"] = ["A valid authenticated user is required."]
            });
        }

        var correlationId = Guid.NewGuid();
        var startedAt = DateTimeOffset.UtcNow;
        var timer = Stopwatch.StartNew();

        try
        {
            await auditRepository.StartAsync(
                correlationId,
                actorUserId,
                string.Join(',', roles.Take(8)),
                "VehicleInventory",
                intentProvider.ProviderName,
                intentProvider.ModelName,
                startedAt,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new AssistantAuditUnavailableException();
        }

        if (!options.AllowedRoles.Any(allowed =>
                roles.Contains(allowed, StringComparer.OrdinalIgnoreCase)))
        {
            await CompleteAuditAsync(correlationId, "RoleDenied", null, null, timer, CancellationToken.None);
            throw new AssistantRoleDeniedException();
        }

        if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 1000)
        {
            await CompleteAuditAsync(correlationId, "RejectedInput", null, null, timer, CancellationToken.None);
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["question"] = ["A question between 1 and 1000 characters is required."]
            });
        }

        if (request.Page is < 1 or > 10000
            || request.PageSize is < 1 or > 50
            || (request.SortBy is not null
                && !VehicleSearchCriteria.AllowedSortFields.Contains(
                    request.SortBy,
                    StringComparer.OrdinalIgnoreCase)))
        {
            await CompleteAuditAsync(correlationId, "RejectedInput", null, null, timer, CancellationToken.None);
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Page, page size, or sort field is outside the allowed range."]
            });
        }

        VehicleSearchIntent intent;
        try
        {
            intent = await intentProvider.InterpretAsync(request.Question, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await CompleteAuditAsync(correlationId, "Cancelled", null, null, timer, CancellationToken.None);
            throw;
        }
        catch (Exception exception) when (exception is not AssistantUnavailableException)
        {
            await CompleteAuditAsync(correlationId, "ProviderFailure", null, null, timer, CancellationToken.None);
            throw new AssistantProviderException();
        }

        if (Validate(intent) is not null)
        {
            // The model returned a structurally-valid but semantically-invalid intent
            // (e.g. unfiltered search, inverted ranges, out-of-range paging). Answer with a
            // clarification instead of failing the whole request with a 502.
            await CompleteAuditAsync(correlationId, "RejectedIntent", null, null, timer, CancellationToken.None);
            return new AssistantSearchResponse(
                correlationId,
                AssistantIntentOutcome.Clarification,
                LocalizedMessage("clarification"),
                [],
                1,
                20,
                0);
        }

        intent = intent with
        {
            Page = request.Page ?? intent.Page,
            PageSize = request.PageSize ?? intent.PageSize,
            SortBy = request.SortBy ?? intent.SortBy,
            Descending = request.Descending ?? intent.Descending
        };

        if (intent.Outcome == AssistantIntentOutcome.Unsupported)
        {
            await CompleteAuditAsync(correlationId, "Unsupported", 0, null, timer, CancellationToken.None);
            return new AssistantSearchResponse(
                correlationId,
                intent.Outcome,
                LocalizedMessage("unsupported"),
                [],
                1,
                20,
                0);
        }

        if (intent.Outcome == AssistantIntentOutcome.Clarification)
        {
            await CompleteAuditAsync(correlationId, "Clarification", 0, null, timer, CancellationToken.None);
            return new AssistantSearchResponse(
                correlationId,
                intent.Outcome,
                LocalizedMessage("clarification"),
                [],
                1,
                20,
                0);
        }

        var filters = new
        {
            MakeSpecified = intent.Make is not null,
            ModelSpecified = intent.Model is not null,
            intent.YearFrom,
            intent.YearTo,
            intent.MileageFrom,
            intent.MileageTo,
            ColorSpecified = intent.Color is not null,
            intent.Status,
            intent.SortBy,
            intent.Descending,
            intent.Page,
            intent.PageSize
        };
        var serializedFilters = JsonSerializer.Serialize(filters, AuditJsonOptions);
        PagedResult<VehicleResponse> result;
        try
        {
            result = await vehicleService.SearchAsync(
                new VehicleSearchCriteria(
                    Search: null,
                    Status: intent.Status,
                    SortBy: intent.SortBy,
                    Descending: intent.Descending,
                    Page: new PageRequest(intent.Page, intent.PageSize),
                    Make: intent.Make,
                    Model: intent.Model,
                    YearFrom: intent.YearFrom,
                    YearTo: intent.YearTo,
                    MileageFrom: intent.MileageFrom,
                    MileageTo: intent.MileageTo,
                    Color: intent.Color),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await CompleteAuditAsync(correlationId, "Cancelled", null, serializedFilters, timer, CancellationToken.None);
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await CompleteAuditAsync(correlationId, "SearchFailure", null, serializedFilters, timer, CancellationToken.None);
            throw;
        }

        var vehicles = result.Items
            .Select(vehicle => new AssistantVehicleResult(
                vehicle.Id,
                vehicle.Make,
                vehicle.Model,
                vehicle.Year,
                vehicle.Color,
                vehicle.Mileage,
                vehicle.Status))
            .ToArray();

        await CompleteAuditAsync(
            correlationId,
            vehicles.Length == 0 ? "NoMatches" : "Success",
            result.TotalCount,
            serializedFilters,
            timer,
            CancellationToken.None);

        return new AssistantSearchResponse(
            correlationId,
            AssistantIntentOutcome.Search,
            result.TotalCount == 0
                ? LocalizedMessage("noMatches")
                : LocalizedMessage("found", result.TotalCount, vehicles.Length),
            vehicles,
            result.Page,
            result.PageSize,
            result.TotalCount,
            intent.SortBy,
            intent.Descending);
    }

    public Task<AssistantAuditPage> GetAuditPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        auditRepository.GetPageAsync(
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 100),
            cancellationToken);

    private bool IsAvailable() =>
        options.Enabled
        && options.RoleFieldMatrixApproved
        && options.AuditPolicyApproved
        && options.ProviderPrivacyApproved
        && options.AllowedRoles.Length > 0;

    private static string? Validate(VehicleSearchIntent intent)
    {
        if (!Enum.IsDefined(intent.Outcome)
            || intent.Page is < 1 or > 10000
            || intent.PageSize is < 1 or > 50
            || intent.YearFrom is < 1886 or > 2200
            || intent.YearTo is < 1886 or > 2200
            || intent.MileageFrom is < 0
            || intent.MileageTo is < 0
            || (intent.YearFrom.HasValue && intent.YearTo.HasValue && intent.YearFrom > intent.YearTo)
            || (intent.MileageFrom.HasValue && intent.MileageTo.HasValue && intent.MileageFrom > intent.MileageTo)
            || (intent.SortBy is not null && !VehicleSearchCriteria.AllowedSortFields.Contains(intent.SortBy, StringComparer.OrdinalIgnoreCase))
            || (intent.Status.HasValue && !Enum.IsDefined(intent.Status.Value))
            || !ValidFilterText(intent.Make, 100)
            || !ValidFilterText(intent.Model, 100)
            || !ValidFilterText(intent.Color, 50)
            || !ValidFilterText(intent.Clarification, 240))
        {
            return "The intent contains invalid fields or values.";
        }

        if (intent.Outcome == AssistantIntentOutcome.Search
            && intent.Make is null
            && intent.Model is null
            && intent.YearFrom is null
            && intent.YearTo is null
            && intent.MileageFrom is null
            && intent.MileageTo is null
            && intent.Color is null
            && intent.Status is null)
        {
            return "An unfiltered inventory search is not allowed.";
        }

        if (intent.Outcome != AssistantIntentOutcome.Search
            && (intent.Make is not null
                || intent.Model is not null
                || intent.YearFrom is not null
                || intent.YearTo is not null
                || intent.MileageFrom is not null
                || intent.MileageTo is not null
                || intent.Color is not null
                || intent.Status is not null))
        {
            return "Non-search intents cannot contain search filters.";
        }

        return null;
    }

    private static bool ValidFilterText(string? value, int maxLength) =>
        value is null || (value.Length <= maxLength
            && !value.Any(char.IsControl)
            && !string.IsNullOrWhiteSpace(value));

    private static string LocalizedMessage(string key, int total = 0, int shown = 0)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return (language, key) switch
        {
            ("fr", "unsupported") => "Je peux uniquement rechercher dans l’inventaire des véhicules.",
            ("fr", "clarification") => "Pouvez-vous préciser les véhicules à trouver?",
            ("fr", "noMatches") => "Aucun véhicule correspondant n’a été trouvé.",
            ("fr", "found") => $"{total} véhicule(s) correspondant(s); {shown} affiché(s) sur cette page.",
            ("es", "unsupported") => "Solo puedo buscar en el inventario de vehículos.",
            ("es", "clarification") => "¿Puede precisar qué vehículos desea encontrar?",
            ("es", "noMatches") => "No se encontraron vehículos coincidentes.",
            ("es", "found") => $"{total} vehículo(s) coincidente(s); {shown} en esta página.",
            ("en", "unsupported") => "I can only search the vehicle inventory.",
            ("en", "clarification") => "Please clarify which vehicles you want to find.",
            ("en", "noMatches") => "No matching vehicles were found.",
            _ => $"Found {total} matching vehicles; showing {shown} on this page."
        };
    }

    private async Task CompleteAuditAsync(
        Guid correlationId,
        string outcome,
        int? resultCount,
        string? filters,
        Stopwatch timer,
        CancellationToken cancellationToken)
    {
        timer.Stop();
        try
        {
            await auditRepository.CompleteAsync(
                correlationId,
                outcome,
                resultCount,
                filters,
                timer.ElapsedMilliseconds,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new AssistantAuditUnavailableException();
        }
    }
}
