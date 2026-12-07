using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Phineas.Api.Authorization;

namespace Phineas.Api.Hubs;

/// <summary>
/// Provides private real-time messaging notifications.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Any)]
public sealed class MessagingHub : Hub
{
    /// <summary>
    /// Registers the connection in its authenticated user's group.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var user = Context.User;

        if (user is null ||
            user.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(user.FindFirst("sub")?.Value) ||
            !user.TryGetAppUserId(out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetUserGroup(userId),
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    internal static string GetUserGroup(Guid userId) =>
        $"messaging:user:{userId:D}";
}
