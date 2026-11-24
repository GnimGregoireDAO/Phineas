# Real-time vehicle status events (SignalR)

The dashboard receives vehicle status changes without polling.

## Hub

| | |
|---|---|
| URL | `/hubs/vehicle-status` |
| Transport | WebSocket (Server-Sent Events / long polling as fallback) |
| Authentication | Clerk JWT, passed as `?access_token=<token>` because browsers cannot set an `Authorization` header on a WebSocket |
| Authorization | any approved role: `Director`, `SalesAdvisor`, `MechanicPreparer` |
| Client methods | none (server-to-client only) |

Negotiate first, then connect with the returned `connectionToken`:

```js
import * as signalR from '@microsoft/signalr'

const connection = new signalR.HubConnectionBuilder()
  .withUrl('/hubs/vehicle-status', { accessTokenFactory: () => clerk.getToken() })
  .build()

connection.on('VehicleStatusChanged', (event) => {
  console.log(event.vehicleId, event.previousStatus, '->', event.newStatus)
})

await connection.start()
```

## Event

`VehicleStatusChanged` is published **after** the status change and its history row
are committed (`IVehicleStatusNotifier`). A failed persistence publishes nothing,
and a failure in the publish itself is logged without failing the HTTP request that
changed the status.

Payload (minimal by design: no VIN, no display name, no note):

```json
{
  "vehicleId": "cf835658-654c-4bfb-904b-22a2c4b85231",
  "previousStatus": "InInspection",
  "newStatus": "Cleaning",
  "changedAt": "2026-01-02T03:04:05+00:00"
}
```

## Local setup

1. Start the API (`dotnet run` from `backend/Phineas.Api`); the hub is mapped automatically.
2. Start the frontend (`npm run dev` from `frontend`).
3. The frontend origin must be listed in `Cors:AllowedOrigins`
   (`backend/Phineas.Api/appsettings.Development.json`): the policy allows
   credentials because SignalR negotiation needs them. Keep the origins explicit —
   do not switch to `AllowAnyOrigin()` together with credentials.
4. Connect through HTTPS or `localhost`. Plain HTTP on a LAN IP is refused by the
   browser for WebSockets and never carries a token in production.

See also [OpenAPI contract](openapi.yml) for the REST routes that produce these events.
