using System.Net.Mail;
using Phineas.Application.Users.DTOs;
using Phineas.Application.Users.Exceptions;
using Phineas.Application.Users.Interfaces;
using Phineas.Application.Users.Options;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Application.Users.Services;

internal sealed class AppUserService(
    IAppUserRepository repository,
    BootstrapDirectorSettings bootstrapSettings) : IAppUserService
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

        var user = new AppUser
        {
            ClerkUserId = clerkUserId,
            Email = email.ToLowerInvariant(),
            DisplayName = NormalizeDisplayName(request.DisplayName, email)
        };

        var initialRole = bootstrapSettings.Emails.Contains(email, StringComparer.OrdinalIgnoreCase)
            ? UserRoleNames.Director
            : bootstrapSettings.DefaultSelfSignupRole;

        var (savedUser, wasCreated) = await repository.UpsertAsync(
            user,
            initialRole,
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

    public async Task<IReadOnlyList<AppUserResponse>> ListUsersAsync(CancellationToken cancellationToken)
    {
        var users = await repository.ListAsync(cancellationToken);

        return users.Select(MapResponse).ToArray();
    }

    public async Task<AppUserResponse> AssignRoleAsync(Guid userId, string roleName, string actingClerkUserId, CancellationToken cancellationToken)
    {
        var actingUser = await repository.GetByClerkUserIdAsync(actingClerkUserId, cancellationToken)
                         ?? throw new UserNotFoundException("The acting user was not found.");

        var updatedUser = await repository.AssignRoleAsync(
            userId, roleName, actingUser.Id, cancellationToken);

        return MapResponse(updatedUser);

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
