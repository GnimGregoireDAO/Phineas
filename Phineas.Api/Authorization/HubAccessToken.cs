using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Phineas.Api.Authorization;

/// <summary>
/// Browsers cannot set an <c>Authorization</c> header on a WebSocket, so the
/// SignalR client forwards the same JWT through the <c>access_token</c> query
/// string. Only hub paths are allowed to read it.
/// </summary>
internal static class HubAccessToken
{
    public static Task UseOnMessageReceived(MessageReceivedContext context)
    {
        if (context.Request.Path.StartsWithSegments("/hubs")
            && context.Request.Query.TryGetValue("access_token", out var accessToken)
            && !string.IsNullOrWhiteSpace(accessToken))
        {
            context.Token = accessToken.ToString();
        }

        return Task.CompletedTask;
    }
}
