
import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import { useAuth } from '@clerk/react'

import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'

import type {
  HubConnection,
} from '@microsoft/signalr'

import { callingHubUrl } from './hubConfig'

import type {
  CallingConnectionStatus,
  CallSignalingInput,
  SessionDescriptionInput,
  IceCandidateInput,
  IncomingCallEvent,
  CallUpdatedEvent,
  MissedCallEvent,
  MissedCallReadEvent,
  CallEndpointReadyEvent,
  SdpOfferEvent,
  SdpAnswerEvent,
  IceCandidateEvent,
} from './types'

interface UseCallingHubOptions {
  onIncomingCall?: (event: IncomingCallEvent) => void
  onCallUpdated?: (event: CallUpdatedEvent) => void
  onMissedCall?: (event: MissedCallEvent) => void
  onMissedCallRead?: (event: MissedCallReadEvent) => void

  onCallEndpointReady?: (
    event: CallEndpointReadyEvent,
  ) => void

  onSdpOffer?: (event: SdpOfferEvent) => void
  onSdpAnswer?: (event: SdpAnswerEvent) => void
  onIceCandidate?: (event: IceCandidateEvent) => void

  onConnected?: () => void
  onReconnecting?: () => void
  onReconnected?: () => void
  onDisconnected?: () => void
}

export function useCallingHub(
  options: UseCallingHubOptions = {},
) {
  const { getToken } = useAuth()

  const connectionRef = useRef<HubConnection | null>(null)

  const handlers = useRef(options)

  const [connectionState, setConnectionState] =
    useState<CallingConnectionStatus>('connecting')

  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    handlers.current = options
  }, [options])

  // Manual reconnection

  const reconnect = useCallback(() => {
    const connection = connectionRef.current

    if (
      connection &&
      connection.state !== HubConnectionState.Disconnected
    ) {
      return
    }

    setConnectionState('connecting')
    setAttempt((current) => current + 1)
  }, [])

  // SignalR lifecycle

  useEffect(() => {
    let active = true

    const connection = new HubConnectionBuilder()
      .withUrl(callingHubUrl(), {
        accessTokenFactory: async () => {
          const token = await getToken()

          if (!token) {
            throw new Error('Missing authentication token.')
          }

          return token
        },
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build()

    connectionRef.current = connection

    // Call lifecycle events

    connection.on(
      'IncomingCall',
      (event: IncomingCallEvent) => {
        if (active) {
          handlers.current.onIncomingCall?.(event)
        }
      },
    )

    connection.on(
      'CallUpdated',
      (event: CallUpdatedEvent) => {
        if (active) {
          handlers.current.onCallUpdated?.(event)
        }
      },
    )

    connection.on(
      'MissedCall',
      (event: MissedCallEvent) => {
        if (active) {
          handlers.current.onMissedCall?.(event)
        }
      },
    )

    connection.on(
      'MissedCallRead',
      (event: MissedCallReadEvent) => {
        if (active) {
          handlers.current.onMissedCallRead?.(event)
        }
      },
    )

    // WebRTC signaling events

    connection.on(
      'CallEndpointReady',
      (event: CallEndpointReadyEvent) => {
        if (active) {
          handlers.current.onCallEndpointReady?.(event)
        }
      },
    )

    connection.on(
      'SdpOffer',
      (event: SdpOfferEvent) => {
        if (active) {
          handlers.current.onSdpOffer?.(event)
        }
      },
    )

    connection.on(
      'SdpAnswer',
      (event: SdpAnswerEvent) => {
        if (active) {
          handlers.current.onSdpAnswer?.(event)
        }
      },
    )

    connection.on(
      'IceCandidate',
      (event: IceCandidateEvent) => {
        if (active) {
          handlers.current.onIceCandidate?.(event)
        }
      },
    )

    // Connection events

    connection.onreconnecting(() => {
      if (!active) {
        return
      }

      setConnectionState('reconnecting')
      handlers.current.onReconnecting?.()
    })

    connection.onreconnected(() => {
      if (!active) {
        return
      }

      setConnectionState('connected')
      handlers.current.onReconnected?.()
    })

    connection.onclose(() => {
      if (!active) {
        return
      }

      setConnectionState('disconnected')
      handlers.current.onDisconnected?.()
    })

    // Start connection

    connection
      .start()
      .then(() => {
        if (!active) {
          return
        }

        setConnectionState('connected')
        handlers.current.onConnected?.()
      })
      .catch(() => {
        if (!active) {
          return
        }

        setConnectionState('disconnected')
        handlers.current.onDisconnected?.()
      })

    // Cleanup

    return () => {
      active = false

      connection.off('IncomingCall')
      connection.off('CallUpdated')
      connection.off('MissedCall')
      connection.off('MissedCallRead')
      connection.off('CallEndpointReady')
      connection.off('SdpOffer')
      connection.off('SdpAnswer')
      connection.off('IceCandidate')

      if (connectionRef.current === connection) {
        connectionRef.current = null
      }

      void connection.stop().catch(() => {
        // The connection is already being disposed.
      })
    }
  }, [getToken, attempt])

  // Access the active connection

  const getConnection = useCallback((): HubConnection => {
    const connection = connectionRef.current

    if (
      !connection ||
      connection.state !== HubConnectionState.Connected
    ) {
      throw new Error('Calling hub is not connected.')
    }

    return connection
  }, [])

  // Join private call group

  const joinCall = useCallback(
    async (input: CallSignalingInput): Promise<void> => {
      await getConnection().invoke<void>(
        'JoinCall',
        input,
      )
    },
    [getConnection],
  )

  // Send SDP offer

  const sendOffer = useCallback(
    async (
      input: SessionDescriptionInput,
    ): Promise<void> => {
      await getConnection().invoke<void>(
        'SendOffer',
        input,
      )
    },
    [getConnection],
  )

  // Send SDP answer

  const sendAnswer = useCallback(
    async (
      input: SessionDescriptionInput,
    ): Promise<void> => {
      await getConnection().invoke<void>(
        'SendAnswer',
        input,
      )
    },
    [getConnection],
  )

  // Send ICE candidate

  const sendIceCandidate = useCallback(
    async (input: IceCandidateInput): Promise<void> => {
      await getConnection().invoke<void>(
        'SendIceCandidate',
        input,
      )
    },
    [getConnection],
  )

  // Leave private call group

  const leaveCall = useCallback(
    async (): Promise<void> => {
      const connection = connectionRef.current

      if (
        !connection ||
        connection.state !== HubConnectionState.Connected
      ) {
        return
      }

      await connection.invoke<void>('LeaveCall')
    },
    [],
  )

  return {
    connectionState,
    reconnect,
    joinCall,
    sendOffer,
    sendAnswer,
    sendIceCandidate,
    leaveCall,
  }
}
