import { useEffect, useRef, useState } from 'react'
import { useAuth } from '@clerk/react'
import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr'
import { vehicleStatusHubUrl } from './hubConfig'

export type VehicleStatusConnectionState =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected'

interface UseVehicleStatusHubOptions {
  onStatusChanged?: () => void
  onReconnected?: () => void
}

// Kept in a ref so the connection itself never has to be rebuilt when the
// caller passes a new callback on every render.
export function useVehicleStatusHub(
  { onStatusChanged, onReconnected }: UseVehicleStatusHubOptions = {},
): VehicleStatusConnectionState {
  const { getToken } = useAuth()
  const [connectionState, setConnectionState] =
    useState<VehicleStatusConnectionState>('connecting')

  const handlers = useRef({ onStatusChanged, onReconnected })

  useEffect(() => {
    handlers.current = { onStatusChanged, onReconnected }
  }, [onReconnected, onStatusChanged])

  useEffect(() => {
    let active = true
    let connection: HubConnection | undefined

    connection = new HubConnectionBuilder()
      .withUrl(vehicleStatusHubUrl(), {
        // Browsers cannot set an Authorization header on a WebSocket.
        accessTokenFactory: async () => (await getToken()) ?? '',
      })
      .withAutomaticReconnect()
      .build()

    connection.on('VehicleStatusChanged', () => handlers.current.onStatusChanged?.())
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
        }
      })
      .catch(() => {
        if (active) {
          setConnectionState('disconnected')
        }
      })

    return () => {
      // React StrictMode mounts twice in development: teardown must invalidate
      // the first connection so its callbacks and reconnects never fire again.
      active = false
      connection?.off('VehicleStatusChanged')
      void connection?.stop()
    }
  }, [getToken])

  return connectionState
}
