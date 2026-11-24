using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Announcements.Exceptions;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Vehicles.Exceptions;

namespace Phineas.Api.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is RequestValidationException validationException)
        {
            var validationProblem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "One or more supplied values are invalid.",
                Instance = httpContext.Request.Path
            };
            validationProblem.Extensions["errors"] = validationException.Errors;

            logger.LogInformation("Rejected a request that failed validation.");
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);

            return true;
        }

        if (exception is ListingProviderRateLimitedException { RetryAfter: { } retryAfter })
        {
            httpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var (statusCode, title, detail) = exception switch
        {
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Invalid request",
                "One or more supplied values are invalid."),
            AppUserConflictException => (
                StatusCodes.Status409Conflict,
                "Account conflict",
                "The identity provider account conflicts with an existing local profile."),
            InvalidRoleException => (
                StatusCodes.Status400BadRequest,
                "Invalid request",
                "The requested role does not exist."
            ),
            LastDirectorException => (
                StatusCodes.Status409Conflict,
                "Account conflict",
                "At least one Director must remain."
            ),
            UserNotFoundException => (
                StatusCodes.Status404NotFound,
                "User not found",
                "The requested user does not exist."
            ),
            VehicleNotFoundException => (
                StatusCodes.Status404NotFound,
                "Vehicle not found",
                "The requested vehicle does not exist."
            ),
            DuplicateVinException => (
                StatusCodes.Status409Conflict,
                "Vehicle conflict",
                "A vehicle with this VIN already exists."
            ),
            VehicleHasDependenciesException => (
                StatusCodes.Status409Conflict,
                "Vehicle conflict",
                "The vehicle still has related records and cannot be deleted."
            ),
            InvalidStatusTransitionException => (
                StatusCodes.Status409Conflict,
                "Invalid status transition",
                "A vehicle cannot move between these two statuses."
            ),
            StatusChangeForbiddenException => (
                StatusCodes.Status403Forbidden,
                "Status change forbidden",
                "None of your roles is allowed to assign this status."
            ),
            VehicleConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Vehicle conflict",
                "The vehicle was modified by another user while its status was being changed."
            ),
            ClientNotFoundException => (
                StatusCodes.Status404NotFound,
                "Client not found",
                "The requested client does not exist."),
            DuplicateClientEmailException => (
                StatusCodes.Status409Conflict,
                "Client conflict",
                "A client with this e-mail address already exists."),

            DocumentNotFoundException => (
                StatusCodes.Status404NotFound,
                "Document not found",
                "The requested document does not exist."),
            DocumentParentRequiredException => (
                StatusCodes.Status400BadRequest,
                "Invalid request",
                "A client, vehicle or transaction must be supplied."),
            DocumentParentNotFoundException => (
                StatusCodes.Status404NotFound,
                "Parent not found",
                "The referenced client, vehicle or transaction does not exist."),
            UnsupportedDocumentException => (
                StatusCodes.Status400BadRequest,
                "Unsupported document",
                "Only non-empty PDF, JPEG or PNG files whose content matches their declared type are accepted."),
            DocumentTooLargeException => (
                StatusCodes.Status413PayloadTooLarge,
                "Document too large",
                "The document exceeds the maximum allowed size."),
            DocumentAccessDeniedException => (
                StatusCodes.Status403Forbidden,
                "Access denied",
                "Your role does not allow access to this document."),
            DocumentStorageException => (
                StatusCodes.Status503ServiceUnavailable,
                "Storage unavailable",
                "The document storage is temporarily unavailable. Try again later."),
            AnnouncementNotFoundException => (
                StatusCodes.Status404NotFound,
                "Announcement not found",
                "The requested announcement does not exist."),
            AnnouncementVehicleNotFoundException => (
                StatusCodes.Status404NotFound,
                "Vehicle not found",
                "The vehicle of the announcement does not exist."),
            InvalidAnnouncementStateException => (
                StatusCodes.Status409Conflict,
                "Invalid announcement state",
                "The announcement status does not allow this operation."),
            ListingVehicleNotFoundException => (
                StatusCodes.Status404NotFound,
                "Vehicle not found",
                "The vehicle to describe does not exist."),
            ListingProviderRateLimitedException => (
                StatusCodes.Status429TooManyRequests,
                "Too many requests",
                "The listing generation service is busy. Try again in a moment."),
            ListingProviderInvalidResponseException => (
                StatusCodes.Status502BadGateway,
                "Invalid provider response",
                "The listing generation service returned an unusable answer. You can write the listing manually."),
            ListingProviderUnavailableException => (
                StatusCodes.Status503ServiceUnavailable,
                "Listing generation unavailable",
                "The listing generation service is unavailable. You can write the listing manually."),
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } => (
                StatusCodes.Status409Conflict,
                "Data conflict",
                "The request conflicts with an existing database record."),
            _ => (0, string.Empty, string.Empty),
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled API request error with status {StatusCode}.", statusCode);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken);

        return true;
    }
}