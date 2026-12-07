# Real-time 1-to-1 audio/video calls and screen sharing (WebRTC)

## User Story

As an authenticated Phineas staff member, I want to initiate and receive private audio and video calls directly from an existing conversation, with the ability to share my screen, so that I can communicate and collaborate with other staff members without leaving the application.

## Objective

Extend the existing real-time private messaging system by integrating WebRTC for peer-to-peer audio, video and screen sharing, using authenticated SignalR communication for signaling and call lifecycle management.

The feature must preserve the existing messaging functionality and vehicle status notifications.

## Functional Requirements

### 1. Call initiation

- Allow users to initiate an audio or video call from an existing private conversation.
- Display audio and video call buttons in the conversation header.
- Restrict calls to eligible and active members of the conversation.
- Display the recipient's name and the current call status.
- Allow the caller to cancel an outgoing call before it is accepted.
- Prevent users from calling themselves.
- Prevent multiple simultaneous calls involving the same user.
- Handle simultaneous call attempts without creating duplicate active sessions.

### 2. Incoming calls

- Display incoming call notifications throughout the authenticated application, regardless of the current page.
- Display the caller's name and the type of incoming call.
- Play an incoming call ringtone when browser audio playback permissions allow it.
- Allow the recipient to accept or decline the call.
- Play an outgoing ringing tone for the caller.
- Stop all ringing sounds when the call is accepted, declined, cancelled or expired.
- Automatically expire unanswered calls after a configurable timeout.
- Record unanswered calls as missed calls.
- Display an appropriate busy status when the recipient is already involved in another call.
- Handle incoming calls across multiple browser tabs without allowing multiple acceptances.

### 3. Audio and video communication

- Establish real-time audio and video communication using WebRTC.
- Support audio-only and video calls.
- Allow users to enable or disable their microphone.
- Allow users to enable or disable their camera.
- Allow users to switch between audio-only and video communication during an active call.
- Display local and remote video streams.
- Display microphone and camera status indicators.
- Handle unavailable media devices and denied browser permissions.
- Allow either participant to terminate the call.
- Release all media devices when the call ends.

### 4. Floating call interface

- Display active calls in a floating interface available throughout the authenticated application.
- Allow users to navigate between Phineas pages without interrupting the call.
- Allow users to minimize and expand the call interface.
- Allow users to reposition the floating call window.
- Provide responsive layouts for supported desktop and mobile browsers.
- Keep the essential call controls accessible while the window is minimized.
- Display the current call duration.
- Display connection and reconnection states.
- Terminate and clean up the call when the user signs out.

### 5. Screen sharing

- Allow either participant to initiate screen sharing during an active call.
- Use the browser's native screen-sharing permission dialog.
- Allow sharing an entire screen, an application window or a browser tab, depending on browser support.
- Allow camera video and screen sharing to remain active simultaneously.
- Display the shared screen separately from the camera streams.
- Allow users to stop screen sharing without terminating the call.
- Detect when screen sharing is stopped through the browser interface.
- Notify the other participant when screen sharing starts or stops.
- Release screen-sharing media tracks when sharing or the call ends.
- Never initiate screen capture without explicit user interaction and permission.

### 6. Call history

Integrate call history directly into the existing private conversation timeline.

Display:

- Incoming and outgoing calls.
- Audio and video call types.
- Call date and time.
- Completed calls.
- Missed calls.
- Declined calls.
- Cancelled calls.
- Failed calls.
- Call duration for established calls.

Call history must remain available after refreshing the application or signing in again, subject to the approved retention policy.

Call history entries must be visually distinguishable from regular text messages.

### 7. Missed calls

- Create a missed call entry when an incoming call expires without being answered.
- Support missed call history when the recipient is offline.
- Display missed call indicators in the relevant conversation.
- Integrate missed call notifications with the existing messaging unread indicator.
- Prevent duplicate missed call entries.
- Allow users to initiate a new call directly from a missed call history entry.
- Persist the read state of missed call notifications.

### 8. Call duration and ringing

- Display the outgoing and incoming ringing states.
- Maintain a configurable ringing timeout.
- Display an elapsed call timer once the media connection is established.
- Synchronize the call timer using server-authoritative timestamps.
- Persist the final call duration.
- Exclude the initial ringing period from the call duration.
- Stop the timer when the call terminates.
- Prevent negative or inconsistent duration values.

### 9. Connection management

- Detect WebRTC connection failures.
- Detect SignalR signaling disconnections.
- Distinguish signaling connectivity from media connectivity.
- Attempt automatic reconnection before terminating an interrupted call.
- Support ICE restart and renegotiation when required.
- Display a reconnecting indicator.
- Preserve an active media connection during temporary signaling interruptions when possible.
- Synchronize call state after SignalR reconnects.
- Terminate the call after the configured recovery timeout if reconnection fails.
- Release media streams, peer connections and server-side call reservations after termination.
- Prevent abandoned call sessions from permanently marking users as busy.

## Technical Requirements

### 10. Backend — ASP.NET Core

Follow the existing Clean Architecture structure.

#### Domain

Introduce the domain entities and enumerations required to represent:

- Call sessions.
- Call participants.
- Call types.
- Call lifecycle states.
- Call termination reasons.
- Call notification read state.

Enforce valid call lifecycle transitions and participant restrictions.

#### Application

Implement the use cases and interfaces required to:

- Initiate a call.
- Accept a call.
- Decline a call.
- Cancel an outgoing call.
- End an active call.
- Retrieve the current call state.
- Retrieve paginated call history.
- Mark missed call notifications as read.
- Validate call membership and user eligibility.
- Manage call expiration and recovery.
- Prevent simultaneous active calls.
- Notify participants of call lifecycle changes.

#### Infrastructure

- Persist call metadata using Entity Framework Core and PostgreSQL.
- Create the required database migrations.
- Enforce concurrency-safe active call reservations.
- Use server-generated identifiers and UTC timestamps.
- Ensure call lifecycle operations are atomic and idempotent where required.
- Implement server-side expiration and abandoned-session cleanup.
- Avoid storing audio, video, screen captures, SDP offers or ICE candidates in permanent call history.

#### API

Provide authenticated operations for:

- Call initiation.
- Call acceptance and rejection.
- Call cancellation.
- Call termination.
- Current call state retrieval.
- Paginated call history.
- Missed call read-state management.

Update the OpenAPI specification and API error documentation.

### 11. SignalR signaling

Implement an authenticated signaling channel dedicated to WebRTC calls.

Support the following signaling operations and notifications:

- Incoming call invitation.
- Call ringing.
- Call accepted.
- Call declined.
- Call cancelled.
- Call missed.
- Recipient busy.
- SDP offer.
- SDP answer.
- ICE candidate exchange.
- Media connection state updates.
- Screen sharing started.
- Screen sharing stopped.
- Call reconnecting.
- Call reconnected.
- Call ended.
- Call failed.

Every signaling operation must validate:

- The authenticated application user.
- The user's eligibility.
- Membership in the corresponding call session.
- The current call lifecycle state.
- The intended signaling recipient.

The server must derive participant identities from authenticated claims rather than trusting client-supplied sender identities.

Signaling events must only be delivered to authorized participants.

The existing messaging and vehicle status hubs must remain functional and isolated.

### 12. WebRTC

Use native browser WebRTC APIs:

- RTCPeerConnection.
- RTCSessionDescription.
- RTCIceCandidate.
- MediaDevices.getUserMedia().
- MediaDevices.getDisplayMedia().
- MediaStream.
- MediaStreamTrack.
- RTCRtpSender.
- RTCRtpTransceiver.

Implement:

- Peer connection initialization.
- SDP offer and answer negotiation.
- ICE candidate exchange and buffering.
- Audio and video track management.
- Independent screen-sharing video tracks.
- Renegotiation when media tracks change.
- Collision-safe negotiation.
- Connection state monitoring.
- ICE restart and recovery.
- Complete peer connection and media track cleanup.

Audio, camera video and screen-sharing streams must be transmitted through WebRTC rather than SignalR.

### 13. STUN and TURN infrastructure

#### Development and prototype

- Configure STUN servers for initial development.
- Validate calls between supported browsers and network configurations.
- Document the limitations of STUN-only connectivity.

#### Production

- Configure a TURN relay before production deployment.
- Support authenticated TURN access.
- Use short-lived TURN credentials where supported.
- Store TURN secrets exclusively on the backend or in secure infrastructure configuration.
- Support relay connectivity when direct peer-to-peer communication fails.
- Test calls across restrictive networks and NAT configurations.
- Document TURN configuration, deployment and operational requirements.

TURN connectivity must be validated before the feature is considered production-ready.

### 14. Frontend — React and TypeScript

Create a dedicated calling feature integrated with the existing messaging system.

Implement:

- Call API client.
- WebRTC signaling client.
- Global call context and provider.
- Call lifecycle management hooks.
- WebRTC peer connection management.
- Audio and video device management.
- Screen-sharing management.
- Ringtone management.
- Incoming call dialog.
- Outgoing call interface.
- Floating active call window.
- Call controls.
- Call duration timer.
- Connection status indicators.
- Call history entries.
- Missed call notifications.
- Loading, error and recovery states.

The global call provider must remain mounted during authenticated route navigation.

Reuse the existing application design system and support French, English and Spanish.

## Security and Privacy Requirements

- Require Clerk authentication for every call operation.
- Restrict calls to eligible, active conversation participants.
- Prevent unauthorized users from accessing call sessions or call history.
- Prevent unauthorized users from sending or receiving signaling events.
- Prevent client-side identity spoofing.
- Validate signaling payload types and sizes.
- Apply rate limits to call invitations and signaling operations.
- Prevent invitation spam and duplicate call sessions.
- Use HTTPS and secure signaling connections in production.
- Use WebRTC encrypted media transport.
- Require explicit browser permissions for microphone, camera and screen capture.
- Never automatically activate a user's camera or microphone without the required consent.
- Never record audio, video or screen-sharing content.
- Never persist raw media streams.
- Avoid logging SDP payloads, ICE candidates, credentials or sensitive personal information.
- Confirm call metadata retention and deletion requirements with the client before implementing the persistence policy.

## Acceptance Criteria

### Call lifecycle

- [ ] An eligible user can initiate an audio call from a private conversation.
- [ ] An eligible user can initiate a video call from a private conversation.
- [ ] The recipient receives an incoming call notification from any authenticated page.
- [ ] Incoming and outgoing ringing sounds stop when the call leaves the ringing state.
- [ ] The recipient can accept or decline a call.
- [ ] The caller can cancel an unanswered call.
- [ ] An unanswered call expires and creates exactly one missed call entry.
- [ ] A busy user cannot participate in another simultaneous call.
- [ ] Concurrent call attempts cannot bypass active call restrictions.
- [ ] Either participant can terminate an active call.

### Audio and video

- [ ] Both participants can communicate using audio.
- [ ] Both participants can communicate using video.
- [ ] Microphones can be muted and unmuted.
- [ ] Cameras can be enabled and disabled.
- [ ] Audio-only calls can transition to video calls.
- [ ] Video calls can transition to audio-only calls.
- [ ] Denied permissions and unavailable devices are handled gracefully.
- [ ] Media devices are released when the call ends.

### Screen sharing

- [ ] Either participant can share their screen.
- [ ] Camera video remains available during screen sharing.
- [ ] Shared content is displayed separately from camera video.
- [ ] Screen sharing can be stopped without ending the call.
- [ ] Stopping screen sharing through the browser updates both interfaces.
- [ ] Screen capture stops when the call ends.

### User interface

- [ ] Active calls remain available while navigating between authenticated pages.
- [ ] The floating call window can be minimized and expanded.
- [ ] Essential controls remain accessible.
- [ ] The elapsed call duration is displayed correctly.
- [ ] Incoming calls and connection states are clearly displayed.
- [ ] French, English and Spanish translations are available.

### Call history

- [ ] Completed calls appear in the corresponding conversation.
- [ ] Missed, declined, cancelled and failed calls are distinguishable.
- [ ] Completed call duration is persisted correctly.
- [ ] Call history remains available after refreshing or signing in again.
- [ ] Missed call notifications update the unread indicator.
- [ ] Reading a missed call notification updates its persisted read state.
- [ ] Duplicate call history entries are prevented.

### Connection recovery

- [ ] Temporary signaling interruptions do not unnecessarily terminate working media connections.
- [ ] Recoverable WebRTC failures trigger a reconnection attempt.
- [ ] Call state is synchronized after reconnection.
- [ ] Unrecoverable connections terminate after the configured timeout.
- [ ] Abandoned sessions do not leave users permanently busy.
- [ ] TURN relay connectivity is validated before production deployment.

### Security

- [ ] Unauthorized users cannot initiate calls involving conversations they do not belong to.
- [ ] Unauthorized users cannot retrieve private call history.
- [ ] Unauthorized users cannot inject signaling messages into another call.
- [ ] Inactive or ineligible users cannot initiate or accept calls.
- [ ] Sender identity spoofing is rejected or ignored.
- [ ] Call invitations and signaling payloads are rate-limited and validated.
- [ ] No audio, video or screen-sharing recordings are persisted.
- [ ] Existing messaging and vehicle status functionality remains operational.

## Automated Testing Requirements

### Backend

- Domain lifecycle transition tests.
- Call initiation and termination tests.
- Participant authorization tests.
- Concurrent call initiation tests.
- Busy-user restriction tests.
- Duplicate acceptance and termination tests.
- Call expiration and missed call tests.
- Call duration calculation tests.
- Call history pagination and persistence tests.
- Missed call read-state tests.
- Signaling authentication and authorization tests.
- Private signaling routing tests.
- Rate-limiting and payload validation tests.
- Abandoned session cleanup tests.
- PostgreSQL integration tests.
- Existing messaging and vehicle status regression tests.

### Frontend

- Call provider lifecycle tests.
- Incoming and outgoing call interface tests.
- Call acceptance and rejection tests.
- Floating call window tests.
- Navigation persistence tests.
- WebRTC negotiation tests using mocked browser APIs.
- Audio and video track management tests.
- Screen-sharing lifecycle tests.
- Ringtone and timeout tests.
- Call duration timer tests.
- Connection recovery tests.
- Call history rendering tests.
- Missed call notification tests.
- Media cleanup tests.
- Permission error tests.
- Existing messaging regression tests.

## Manual End-to-End Testing

Validate the following scenarios using multiple authenticated accounts:

1. Audio calls.
2. Video calls.
3. Switching between audio and video.
4. Incoming calls from different application pages.
5. Floating call navigation and minimization.
6. Simultaneous camera video and screen sharing.
7. Missed, declined and cancelled calls.
8. Call duration and persisted history.
9. Busy-user restrictions.
10. Network interruption and reconnection.
11. Microphone and camera permission failures.
12. Unauthorized signaling and call history access.
13. Calls between different networks using TURN.
14. Existing messaging and vehicle status regression.

## Documentation

Update:

- OpenAPI specification.
- SignalR signaling documentation.
- WebRTC architecture documentation.
- Call lifecycle documentation.
- Database schema documentation.
- STUN and TURN configuration guide.
- Browser compatibility documentation.
- Security and privacy documentation.
- Manual testing procedures.

## Dependencies

- Existing real-time 1-to-1 messaging feature.
- Clerk authentication.
- Existing application user and role management.
- PostgreSQL and Entity Framework Core.
- SignalR.
- Browser WebRTC support.
- Secure browser context.
- STUN infrastructure.
- TURN infrastructure before production.

## Out of Scope

- Group calls.
- Conference rooms.
- Call waiting.
- Audio and video recording.
- Screen-sharing recording.
- Automatic transcription.
- AI-generated call summaries.
- Telephone network integration.
- External guest calls.
- Push notifications when the application is completely closed.
- Remote desktop control.
- Background replacement and video effects.
- Application-level end-to-end encryption beyond standard WebRTC transport security.

## Definition of Done

- [ ] Backend implementation follows Clean Architecture.
- [ ] Database migrations are created and validated.
- [ ] Frontend implementation is integrated into the authenticated application.
- [ ] Audio, video and screen sharing work correctly.
- [ ] Call history and missed call notifications are persisted.
- [ ] Call security and concurrency restrictions are enforced.
- [ ] Automated backend and frontend tests pass.
- [ ] Manual end-to-end scenarios are validated.
- [ ] Existing features pass regression testing.
- [ ] Technical documentation is updated.
- [ ] Retention and deletion requirements are confirmed and documented.
- [ ] GitLab CI/CD pipeline passes.
- [ ] Code review is completed.
- [ ] TURN connectivity is validated before production release.
