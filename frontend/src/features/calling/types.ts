export type CallType = 'Audio' | 'Video'

export type CallStatus =
  | 'Ringing'
  | 'Accepted'
  | 'Reconnecting'
  | 'Connected'
  | 'Missed'
  | 'Declined'
  | 'Cancelled'
  | 'Failed'
  | 'Ended'

export type CallTerminationReason =
  | 'None'
  | 'Declined'
  | 'Cancelled'
  | 'Missed'
  | 'Failed'
  | 'ParticipantEnded'
  | 'RecoveryTimeout'
  | 'SignOut'
  | 'Busy'

export interface CallResponse {
  id: string
  conversationId: string
  initiatorId: string
  recipientId: string
  initiatorDisplayName: string
  recipientDisplayName: string
  callType: CallType
  status: CallStatus
  terminationReason: CallTerminationReason
  createdAt: string
  acceptedAt: string | null
  connectedAt: string | null
  endedAt: string | null
  ringingExpiresAt: string | null
  durationSeconds: number
  missedNotificationRead: boolean
}

export interface IncomingCallEvent {
  callId: string
  conversationId: string
  initiatorId: string
  initiatorDisplayName: string
  callType: CallType
  ringingExpiresAt: string | null
}

export interface SignalingEvent {
  callId: string
  senderId: string
  payload: unknown
}
