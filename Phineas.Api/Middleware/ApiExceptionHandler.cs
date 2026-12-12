using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Npgsql;
using Phineas.Api.Resources;
using Phineas.Application.Announcements.Exceptions;
using Phineas.Application.Assistant.Exceptions;
using Phineas.Application.Calling;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Messaging;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Vehicles.Exceptions;

namespace Phineas.Api.Middleware;

internal sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IStringLocalizer<ApiMessages> localizer) : IExceptionHandler
{
    public const string ValidationFailedCode = "validation.failed";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is RequestValidationException validationException)
        {
            var validationProblem = CreateProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                ValidationFailedCode,
                null);
            validationProblem.Extensions["errors"] = validationException.Errors;

            logger.LogInformation("Rejected a request that failed validation.");
            await WriteAsync(httpContext, validationProblem, cancellationToken);

            return true;
        }

        if (Map(exception) is not { } error)
        {
            return false;
        }

        if (exception is ListingProviderRateLimitedException { RetryAfter: { } retryAfter })
        {
            httpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        if (exception is CallRateLimitedException callRateLimitedException)
        {
            httpContext.Response.Headers.RetryAfter =
                Math.Max(
                    1,
                    (int)Math.Ceiling(
                        callRateLimitedException.RetryAfter.TotalSeconds))
                .ToString(CultureInfo.InvariantCulture);
        }

        logger.LogWarning(
            exception,
            "Handled API request error {ErrorCode} with status {StatusCode}.",
            error.Code,
            error.Status);
        await WriteAsync(
            httpContext,
            CreateProblem(httpContext, error.Status, error.Code, exception.Message),
            cancellationToken);

        return true;
    }

    internal static (int Status, string Code)? Map(Exception exception) => exception switch
    {
        ArgumentException => (StatusCodes.Status400BadRequest, "request.invalid"),
        ConversationNotFoundException =>
            (StatusCodes.Status404NotFound, "messaging.conversation_not_found"),
        MessagingAccessDeniedException =>
            (StatusCodes.Status403Forbidden, "messaging.access_denied"),
        CallNotFoundException =>
            (StatusCodes.Status404NotFound, "calling.not_found"),
        CallAccessDeniedException =>
            (StatusCodes.Status403Forbidden, "calling.access_denied"),
        CallConflictException =>
            (StatusCodes.Status409Conflict, "calling.conflict"),
        CallExpiredException =>
            (StatusCodes.Status409Conflict, "calling.expired"),
        CallRateLimitedException =>
            (StatusCodes.Status429TooManyRequests, "calling.rate_limited"),
        AppUserConflictException => (StatusCodes.Status409Conflict, "user.account_conflict"),
        InvalidRoleException => (StatusCodes.Status400BadRequest, "user.invalid_role"),
        LastDirectorException => (StatusCodes.Status409Conflict, "user.last_director"),
        UserNotFoundException => (StatusCodes.Status404NotFound, "user.not_found"),
        VehicleNotFoundException => (StatusCodes.Status404NotFound, "vehicle.not_found"),
        DuplicateVinException => (StatusCodes.Status409Conflict, "vehicle.duplicate_vin"),
        VehicleHasDependenciesException => (StatusCodes.Status409Conflict, "vehicle.has_dependencies"),
        InvalidStatusTransitionException => (StatusCodes.Status409Conflict, "vehicle.invalid_status_transition"),
        StatusChangeForbiddenException => (StatusCodes.Status403Forbidden, "vehicle.status_change_forbidden"),
        VehicleConcurrencyException => (StatusCodes.Status409Conflict, "vehicle.concurrency_conflict"),
        VehicleDefectNotFoundException => (StatusCodes.Status404NotFound, "vehicle.defect_not_found"),
        VehicleDefectConflictException => (StatusCodes.Status409Conflict, "vehicle.defect_conflict"),
        DuplicateReferenceException => (StatusCodes.Status409Conflict, "reference.duplicate"),
        VehicleLocationConflictException => (StatusCodes.Status409Conflict, "vehicle.location_conflict"),
        VehicleReferenceNotFoundException => (StatusCodes.Status404NotFound, "reference.not_found"),
        ClientNotFoundException => (StatusCodes.Status404NotFound, "client.not_found"),
        DuplicateClientEmailException => (StatusCodes.Status409Conflict, "client.duplicate_email"),
        DocumentNotFoundException => (StatusCodes.Status404NotFound, "document.not_found"),
        DocumentParentRequiredException => (StatusCodes.Status400BadRequest, "document.parent_required"),
        DocumentParentNotFoundException => (StatusCodes.Status404NotFound, "document.parent_not_found"),
        UnsupportedDocumentException => (StatusCodes.Status400BadRequest, "document.unsupported"),
        DocumentTooLargeException => (StatusCodes.Status413PayloadTooLarge, "document.too_large"),
        DocumentAccessDeniedException => (StatusCodes.Status403Forbidden, "document.access_denied"),
        DocumentStorageException => (StatusCodes.Status503ServiceUnavailable, "document.storage_unavailable"),
        AnnouncementNotFoundException => (StatusCodes.Status404NotFound, "announcement.not_found"),
        AnnouncementVehicleNotFoundException => (StatusCodes.Status404NotFound, "announcement.vehicle_not_found"),
        InvalidAnnouncementStateException => (StatusCodes.Status409Conflict, "announcement.invalid_state"),
        ListingVehicleNotFoundException => (StatusCodes.Status404NotFound, "listing.vehicle_not_found"),
        ListingProviderRateLimitedException => (StatusCodes.Status429TooManyRequests, "listing.rate_limited"),
        ListingProviderInvalidResponseException => (StatusCodes.Status502BadGateway, "listing.invalid_response"),
        ListingProviderUnavailableException => (StatusCodes.Status503ServiceUnavailable, "listing.unavailable"),
        AssistantUnavailableException => (StatusCodes.Status503ServiceUnavailable, "assistant.unavailable"),
        AssistantAuditUnavailableException => (StatusCodes.Status503ServiceUnavailable, "assistant.audit_unavailable"),
        AssistantProviderException => (StatusCodes.Status502BadGateway, "assistant.provider_failed"),
        AssistantRoleDeniedException => (StatusCodes.Status403Forbidden, "assistant.role_denied"),
        TransactionNotFoundException => (StatusCodes.Status404NotFound, "transaction.not_found"),
        TransactionNotPendingException => (StatusCodes.Status409Conflict, "transaction.not_pending"),
        TransactionPaymentRequiredException => (StatusCodes.Status409Conflict, "payment.required"),
        TransactionReferenceNotFoundException => (StatusCodes.Status404NotFound, "transaction.reference_not_found"),
        VehicleAlreadyInTransactionException => (StatusCodes.Status409Conflict, "transaction.vehicle_already_in_transaction"),
        VehicleNotSellableException => (StatusCodes.Status409Conflict, "transaction.vehicle_not_sellable"),
        PaymentNotAllowedException => (StatusCodes.Status409Conflict, "payment.not_allowed"),
        PaymentProviderUnavailableException => (StatusCodes.Status503ServiceUnavailable, "payment.unavailable"),
        InvalidPaymentWebhookException => (StatusCodes.Status400BadRequest, "payment.invalid_webhook"),
        PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } =>
            (StatusCodes.Status409Conflict, "data.conflict"),
        _ => null
    };

    private ProblemDetails CreateProblem(HttpContext httpContext, int status, string code, string? fallbackDetail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = Translate($"{code}.title", code),
            Detail = Translate($"{code}.detail", fallbackDetail ?? code),
            Instance = httpContext.Request.Path
        };
        problem.Extensions["code"] = code;

        return problem;
    }

    private string Translate(string key, string fallback)
    {
        var value = localizer[key];

        return value.ResourceNotFound ? fallback : value.Value;
    }

    private static async Task WriteAsync(
        HttpContext httpContext,
        ProblemDetails problem,
        CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    }
}