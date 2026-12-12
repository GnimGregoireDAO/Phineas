import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import { useAuth } from '@clerk/react'

import {
  HubConnectionBuilder,
} from '@microsoft/signalr'

import { messagingHubUrl } from './hubConfig'

import type {
  ConversationCreatedEvent,
  MessageReceivedEvent,
  MessagingConnectionStatus,
  ReadStateUpdatedEvent,
} from './types'

interface UseMessagingHubOptions {
  onMessageReceived?: (
    event: MessageReceivedEvent,
  ) => void

  onConversationCreated?: (
    event: ConversationCreatedEvent,
  ) => void

  onReadStateUpdated?: (
    event: ReadStateUpdatedEvent,
  ) => void

  onConnected?: () => void
  onReconnected?: () => void
}

export function useMessagingHub(
  options: UseMessagingHubOptions = {},
) {
  const { getToken } = useAuth()

  const [connectionState, setConnectionState] =
    useState<MessagingConnectionStatus>('connecting')

  const [attempt, setAttempt] = useState(0)

  const handlers = useRef(options)

  useEffect(() => {
    handlers.current = options
  }, [options])

  const reconnect = useCallback(() => {
    setConnectionState('connecting')
    setAttempt((current) => current + 1)
  }, [])

  useEffect(() => {
    let active = true

    const connection = new HubConnectionBuilder()
      .withUrl(messagingHubUrl(), {
        accessTokenFactory: async () => {
          const token = await getToken()

          if (!token) {
            throw new Error('Missing authentication token.')
          }

          return token
        },
      })
      .withAutomaticReconnect()
      .build()

    connection.on(
      'MessageReceived',
      (event: MessageReceivedEvent) => {
        if (active) {
          handlers.current.onMessageReceived?.(event)
        }
      },
    )

    connection.on(
      'ConversationCreated',
      (event: ConversationCreatedEvent) => {
        if (active) {
          handlers.current.onConversationCreated?.(event)
        }
      },
    )

    connection.on(
      'ReadStateUpdated',
      (event: ReadStateUpdatedEvent) => {
        if (active) {
          handlers.current.onReadStateUpdated?.(event)
        }
      },
    )

    connection.onreconnecting(() => {
      if (active) {
        setConnectionState('reconnecting')
      }
    })

    connection.onreconnected(() => {
      if (!active) {
        return
      }

      setConnectionState('connected')
      handlers.current.onReconnected?.()
    })

    connection.onclose(() => {
      if (active) {
        setConnectionState('disconnected')
      }
    })

    connection
      .start()
      .then(() => {
        if (active) {
          setConnectionState('connected')
          handlers.current.onConnected?.()
        }
      })
      .catch(() => {
        if (active) {
          setConnectionState('disconnected')
        }
      })

    return () => {
      active = false

      connection.off('MessageReceived')
      connection.off('ConversationCreated')
      connection.off('ReadStateUpdated')

      void connection.stop().catch(() => {
        // The connection is already being disposed.
      })
    }
  }, [getToken, attempt])

  return {
    connectionState,
    reconnect,
  }
}