import { createContext, useContext } from 'react'
import type { MessagingConnectionStatus } from './types'

export interface MessagingContextValue {
  connectionState: MessagingConnectionStatus
  unreadCount: number | null
  revision: number
  messageRevision: number
  reconnect: () => void
  refresh: () => void
}

export const MessagingContext =
  createContext<MessagingContextValue | null>(null)

export function useMessaging(): MessagingContextValue {
  const context = useContext(MessagingContext)

  if (!context) {
    throw new Error(
      'useMessaging must be used inside MessagingProvider.',
    )
  }

  return context
}
