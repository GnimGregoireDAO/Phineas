// Call lifecycle
import type { PagedResult } from '../vehicles/types'

export interface CallHistoryPaginationParams {
  page?: number
  pageSize?: number
}

export type PagedCallHistory =
  PagedResult<CallHistoryResponse>
export type CallType = 'Audio' | 'Video'

export type CallStatus =
  | 'Ringing'
  | 'Connecting'
  | 'Active'
  | 'Reconnecting'
  | 'Completed'
  | 'Missed'
  | 'Declined'
  | 'Cancelled'
  | 'Failed'

export type CallTerminationReason =
  | 'HangUp'
  | 'Declined'
  | 'Cancelled'
  | 'RingingTimeout'
  | 'ReconnectionTimeout'
  | 'MediaConnectionFailed'
  | 'SignedOut'
  | 'AccessRevoked'
  | 'ConnectionTimeout'
  | 'HeartbeatTimeout'

export interface CallResponse {
  id: string
  conversationId: string
  callerId: string
  recipientId: string
  type: CallType
  status: CallStatus
  terminationReason: CallTerminationReason | null
  createdAt: string
  ringingExpiresAt: string
  acceptedAt: string | null
  connectedAt: string | null
  callerMediaConnected: boolean
  recipientMediaConnected: boolean
  mediaConnectionGeneration: number
  endedAt: string | null
  connectionExpiresAt: string | null
  reconnectionExpiresAt: string | null
  missedCallReadAt: string | null
  durationSeconds: number
  serverTime: string
}

export interface CallHistoryResponse {
  id: string
  conversationId: string
  callerId: string
  recipientId: string
  type: CallType
  status: CallStatus
  terminationReason: CallTerminationReason | null
  createdAt: string
  connectedAt: string | null
  endedAt: string | null
  durationSeconds: number
  isMissedCallUnread: boolean
}

// REST inputs

export interface InitiateCallInput {
  conversationId: string
  type: CallType
  endpointId: string
}

export interface CallEndpointInput {
  endpointId: string
}

export interface MediaConnectionInput {
  endpointId: string
  generation: number
}

export interface MissedCallCountResponse {
  count: number
}

// SignalR connection

export type CallingConnectionStatus =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected'

// SignalR inputs

export interface CallSignalingInput {
  callId: string
  endpointId: string
  generation: number
}

export interface SessionDescriptionInput
  extends CallSignalingInput {
  negotiationId: string
  screenStreamId?: string | null
  sdp: string
}

export interface IceCandidateInput
  extends CallSignalingInput {
  candidate: string
  sdpMid: string | null
  sdpMLineIndex: number | null
  usernameFragment: string | null
}

// SignalR events

export type IncomingCallEvent = CallResponse

export type CallUpdatedEvent = CallResponse

export type MissedCallEvent = CallResponse

export interface MissedCallReadEvent {
  callId: string
}

export interface CallEndpointReadyEvent {
  callId: string
  senderId: string
  generation: number
}

export interface SdpOfferEvent
  extends CallEndpointReadyEvent {
  negotiationId: string
  screenStreamId?: string | null
  type: 'offer'
  sdp: string
}

export interface SdpAnswerEvent
  extends CallEndpointReadyEvent {
  negotiationId: string
  screenStreamId?: string | null
  type: 'answer'
  sdp: string
}

export interface IceCandidateEvent
  extends CallEndpointReadyEvent {
  candidate: string
  sdpMid: string | null
  sdpMLineIndex: number | null
  usernameFragment: string | null
}

// WebRTC client state

export type WebRTCConnectionStatus =
  RTCPeerConnectionState

export type WebRTCSignalingStatus =
  RTCSignalingState

export type WebRTCIceConnectionStatus =
  RTCIceConnectionState

export interface MediaDeviceState {
  microphoneEnabled: boolean
  cameraEnabled: boolean
}

export interface CallMediaState {
  localStream: MediaStream | null
  remoteStream: MediaStream | null
  connectionState: WebRTCConnectionStatus
  microphoneEnabled: boolean
  cameraEnabled: boolean
}
