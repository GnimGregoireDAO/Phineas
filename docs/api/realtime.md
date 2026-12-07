# Real-time events (SignalR)
---

## Private messaging notifications

The messaging feature provides private real-time notifications
between eligible authenticated application users.

Messages are persisted through the REST API. SignalR is used
for notifications only and is not the source of truth.

### Messaging hub

| | |
|---|---|
| URL | `/hubs/messaging` |
| Transport | WebSocket, Server-Sent Events or long polling |
| Authentication | Clerk JWT |
| Authorization | `Director`, `SalesAdvisor`, `MechanicPreparer` |
| Client methods | None (server-to-client only) |
| Group assignment | Server-side, based on the authenticated application user |
| Persistence | PostgreSQL through the REST API |

### Security

Each authenticated connection is assigned to its private group:

`messaging:user:{userId}`

The user identifier is resolved from the authenticated application
identity, not from client-provided parameters.

Clients cannot join arbitrary groups or publish messages directly
through the hub.

Conversation membership is validated by the REST API before
accessing message history, sending messages or updating read state.

Notifications contain identifiers and sequence numbers only.
Message content, email addresses and display names are not
included in SignalR payloads.

### Events

#### MessageReceived

Published after a message has been successfully persisted.

Target: the intended recipient's private group.

```json
{
  "messageId": "cf835658-654c-4bfb-904b-22a2c4b85231",
  "conversationId": "af835658-654c-4bfb-904b-22a2c4b85232",
  "sequenceNumber": 1
}
```

The recipient retrieves the updated message history and unread
state through the REST API.

#### ConversationCreated

Published when a new private conversation is successfully created.

Target: the intended recipient's private group.

```json
{
  "conversationId": "af835658-654c-4bfb-904b-22a2c4b85232"
}
```

Creating an existing conversation does not publish another
notification.

Concurrent requests between the same two users resolve to a
single conversation.

#### ReadStateUpdated

Published after a read-state update has been persisted.

Target: the private group of the user who updated their read state.

```json
{
  "conversationId": "af835658-654c-4bfb-904b-22a2c4b85232",
  "lastReadSequence": 1
}
```

This event synchronizes the user's unread state across their
connected sessions.

It is not a read receipt sent to the other participant.

### Client connection

```js
import * as signalR from '@microsoft/signalr'

const connection = new signalR.HubConnectionBuilder()
  .withUrl('/hubs/messaging', {
    accessTokenFactory: async () => {
      const token = await clerk.getToken()

      if (!token) {
        throw new Error('Authentication required')
      }

      return token
    }
  })
  .withAutomaticReconnect()
  .build()

connection.on('MessageReceived', (event) => {
  // Refresh conversation history and unread state.
})

connection.on('ConversationCreated', (event) => {
  // Refresh the conversation list.
})

connection.on('ReadStateUpdated', (event) => {
  // Refresh the unread state.
})

connection.onreconnecting(() => {
  // Display the reconnecting state.
})

connection.onreconnected(() => {
  // Reload conversations, active message history and unread state.
})

connection.onclose(() => {
  // Display the disconnected state and allow reconnection.
})

await connection.start()
```

The example illustrates the connection lifecycle. Actual data
refreshing and UI updates are handled by the frontend.

### REST endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/messaging/users` | List eligible recipients |
| GET | `/api/v1/conversations` | List private conversations |
| POST | `/api/v1/conversations` | Get or create a conversation |
| GET | `/api/v1/conversations/{conversationId}` | Retrieve conversation details |
| GET | `/api/v1/conversations/{conversationId}/messages` | Retrieve paginated message history |
| POST | `/api/v1/conversations/{conversationId}/messages` | Persist and send a message |
| PUT | `/api/v1/conversations/{conversationId}/read` | Update the read position |

See the [OpenAPI contract](openapi.yml) for request and response
schemas.

### Reconnection and recovery

SignalR notifications are not guaranteed to be delivered while
a client is disconnected.

After reconnecting, the client must:

1. Reload the conversation list.
2. Reload the active conversation's message history.
3. Retrieve additional history pages when necessary.
4. Reconcile messages using their identifiers and sequence numbers.
5. Refresh unread counts and read positions.

The client must not depend exclusively on SignalR notifications
to reconstruct message history.

Automatic reconnection does not retry an initial connection
failure. The frontend must handle initial connection failures
separately.

### Message validation

- Messages are plain text.
- Empty or whitespace-only messages are rejected.
- Maximum message length: 4000 characters.
- Message sending is limited to 30 requests per minute per user.
- Sender identity and message timestamps are assigned by the server.
- Message sequence numbers are assigned by the server.
- Read positions cannot move backwards.

### Notification failure

Notifications are published only after successful persistence.

The notification publisher uses a five-second cancellation timeout.

If a notification cannot be delivered, a generic warning is logged.
The notification failure does not invalidate the persisted message
or fail the successful REST operation.

Message bodies and personal information are not included in
notification failure logs.

### Scope

The messaging hub is independent of the vehicle status hub.

The following features are outside the current implementation:

- Group conversations.
- File attachments.
- Message editing and deletion.
- Email and SMS notifications.
- End-to-end encryption.

## Vehicle status notifications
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

1. Start the API (`dotnet run` from `Phineas.Api`); the hub is mapped automatically.
2. Start the frontend (`npm run dev` from `frontend`).
3. The frontend origin must be listed in `Cors:AllowedOrigins`
   (`Phineas.Api/appsettings.Development.json`): the policy allows
   credentials because SignalR negotiation needs them. Keep the origins explicit —
   do not switch to `AllowAnyOrigin()` together with credentials.
4. Connect through HTTPS or `localhost`. Plain HTTP on a LAN IP is refused by the
   browser for WebSockets and never carries a token in production.

See also [OpenAPI contract](openapi.yml) for the REST routes that produce these events.
