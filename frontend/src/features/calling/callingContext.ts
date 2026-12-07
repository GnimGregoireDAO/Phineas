import { createContext, useContext } from 'react'
import type { CallResponse, CallType } from './types'

export interface CallingContextValue {
  call: CallResponse | null
  busy: boolean
  missedCount: number
  historyRevision: number
  startCall: (conversationId: string, type: CallType) => void
  markMissedRead: (callId: string) => void
}

export const CallingContext = createContext<CallingContextValue | null>(null)

export function useCalling() {
  return useContext(CallingContext)
}
