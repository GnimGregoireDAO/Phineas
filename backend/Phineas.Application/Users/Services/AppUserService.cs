using System.Net.Mail;
using Phineas.Application.Users.DTOs;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Application.Users.Services;

internal sealed class AppUserService(IAppUserRepository repository) : IAppUserService
{
    public async Task<SyncCurrentUserResult> SynchronizeCurrentUserAsync(
        SyncCurrentUserRequest request,
        CancellationToken cancellationToken)
    {
        var clerkUserId = request.ClerkUserId.Trim();
        var email = request.Email.Trim();

        if (clerkUserId.Length is 0 or > 256)
        {
            throw new ArgumentException("The Clerk user identifier is invalid.", nameof(request));
        }

        if (!MailAddress.TryCreate(email, out var mailAddress)
            || !string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The email claim is invalid.", nameof(request));
        }

        if (request.AccountType is not (
            UserRoleNames.Director
            or UserRoleNames.SalesAdvisor
            or UserRoleNames.MechanicPreparer))
        {
            throw new ArgumentException("The selected account type is invalid.", nameof(request));
        }

        var user = new AppUser
        {
            ClerkUserId = clerkUserId,
            Email = email.ToLowerInvariant(),
            DisplayName = NormalizeDisplayName(request.DisplayName, email)
        };

        var (savedUser, wasCreated) = await repository.UpsertAsync(
            user,
            request.AccountType,
            cancellationToken);

        return new SyncCurrentUserResult(MapResponse(savedUser), wasCreated);
    }

    public async Task<AppUserResponse?> GetCurrentUserAsync(
        string clerkUserId,
        CancellationToken cancellationToken)
    {
        var user = await repository.GetByClerkUserIdAsync(clerkUserId, cancellationToken);

        return user is null ? null : MapResponse(user);
    }

    private static string NormalizeDisplayName(string? displayName, string email)
    {
        var normalizedName = displayName?.Trim();

        return string.IsNullOrWhiteSpace(normalizedName)
            ? email[..email.IndexOf('@')]
            : normalizedName[..Math.Min(normalizedName.Length, 200)];
    }

    private static AppUserResponse MapResponse(AppUser user) =>
        new(
            user.Id,
            user.Email,
            user.DisplayName,
            user.IsActive,
            user.Roles.Select(role => role.Name).Order(StringComparer.Ordinal).ToArray());
}
