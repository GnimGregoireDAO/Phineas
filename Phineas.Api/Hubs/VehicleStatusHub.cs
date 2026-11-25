using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Phineas.Api.Authorization;

namespace Phineas.Api.Hubs;

/// <summary>
/// Server-to-client real-time channel for committed vehicle status changes.
/// The hub exposes no client methods: browsers only receive events.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Any)]
public sealed class VehicleStatusHub : Hub;
