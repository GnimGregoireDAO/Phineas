import { createContext, useContext } from 'react'
import type { CallResponse, CallType } from './types'

export interface CallingContextValue {
  activeCall: CallResponse | null
  incomingCall: CallResponse | IncomingCallView | null
  localStream: MediaStream | null
  remoteStream: MediaStream | null
  screenStream: MediaStream | null
  microphoneEnabled: boolean
  cameraEnabled: boolean
  isMinimized: boolean
  initiate: (conversationId: string, callType: CallType) => Promise<void>
  accept: () => Promise<void>
  decline: () => Promise<void>
  cancel: () => Promise<void>
  end: () => Promise<void>
  toggleMicrophone: () => void
  toggleCamera: () => Promise<void>
  switchToAudio: () => Promise<void>
  switchToVideo: () => Promise<void>
  startScreenShare: () => Promise<void>
  stopScreenShare: () => void
  setMinimized: (value: boolean) => void
  connectionStatus: 'connecting' | 'connected' | 'reconnecting' | 'disconnected'
}

export interface IncomingCallView {
  id: string
  conversationId: string
  initiatorId: string
  initiatorDisplayName: string
  callType: CallType
  ringingExpiresAt: string | null
  status: 'Ringing'
}

export const CallingContext = createContext<CallingContextValue>({
  activeCall: null,
  incomingCall: null,
  localStream: null,
  remoteStream: null,
  screenStream: null,
  microphoneEnabled: true,
  cameraEnabled: true,
  isMinimized: false,
  initiate: async () => {},
  accept: async () => {},
  decline: async () => {},
  cancel: async () => {},
  end: async () => {},
  toggleMicrophone: () => {},
  toggleCamera: async () => {},
  switchToAudio: async () => {},
  switchToVideo: async () => {},
  startScreenShare: async () => {},
  stopScreenShare: () => {},
  setMinimized: () => {},
  connectionStatus: 'disconnected',
})

export function useCalling(): CallingContextValue {
  return useContext(CallingContext)
}
