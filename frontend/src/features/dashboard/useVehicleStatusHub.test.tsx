import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useVehicleStatusHub } from './useVehicleStatusHub'

interface FakeConnection {
  url: string
  accessTokenFactory?: () => Promise<string>
  handlers: Record<string, () => void>
  on: (method: string, handler: () => void) => void
  off: (method: string) => void
  onreconnecting: (handler: () => void) => void
  onreconnected: (handler: () => void) => void
  onclose: (handler: () => void) => void
  start: () => Promise<void>
  stop: () => Promise<void>
}

const harness = vi.hoisted(() => {
  const connections: FakeConnection[] = []
  const getToken = vi.fn(async () => 'clerk-token')

  return { connections, getToken }
})

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    private url = ''

    private options: { accessTokenFactory?: () => Promise<string> } = {}

    withUrl(url: string, options: { accessTokenFactory?: () => Promise<string> }) {
      this.url = url
      this.options = options
      return this
    }

    withAutomaticReconnect() {
      return this
    }

    build(): FakeConnection {
      const connection: FakeConnection = {
        url: this.url,
        accessTokenFactory: this.options.accessTokenFactory,
        handlers: {},
        on: vi.fn((method: string, handler: () => void) => {
          connection.handlers[method] = handler
        }),
        off: vi.fn((method: string) => {
          delete connection.handlers[method]
        }),
        onreconnecting: vi.fn((handler: () => void) => {
          connection.handlers.reconnecting = handler
        }),
        onreconnected: vi.fn((handler: () => void) => {
          connection.handlers.reconnected = handler
        }),
        onclose: vi.fn((handler: () => void) => {
          connection.handlers.close = handler
        }),
        start: vi.fn(async () => undefined),
        stop: vi.fn(async () => undefined),
      }

      harness.connections.push(connection)
      return connection
    }
  },
}))

vi.mock('@clerk/react', () => ({
  useAuth: () => ({ getToken: harness.getToken }),
}))

function lastConnection(): FakeConnection {
  return harness.connections[harness.connections.length - 1]
}

describe('useVehicleStatusHub', () => {
  beforeEach(() => {
    harness.connections.length = 0
    harness.getToken.mockClear()
  })

  it('connects to the hub URL derived from the API base and reports connected', async () => {
    const { result } = renderHook(() => useVehicleStatusHub())

    expect(result.current).toBe('connecting')

    await waitFor(() => expect(result.current).toBe('connected'))

    const connection = lastConnection()
    expect(connection.url).toBe('http://localhost:5131/hubs/vehicle-status')
    expect(connection.accessTokenFactory).toBeDefined()
    await expect(connection.accessTokenFactory?.()).resolves.toBe('clerk-token')
  })

  it('refetches once per status event', async () => {
    const onStatusChanged = vi.fn()

    renderHook(() => useVehicleStatusHub({ onStatusChanged }))
    await waitFor(() => expect(lastConnection().handlers.VehicleStatusChanged).toBeDefined())

    act(() => {
      lastConnection().handlers.VehicleStatusChanged()
      lastConnection().handlers.VehicleStatusChanged()
    })

    expect(onStatusChanged).toHaveBeenCalledTimes(2)
  })

  it('refetches after a successful reconnect and reports reconnecting first', async () => {
    const onReconnected = vi.fn()
    const { result } = renderHook(() => useVehicleStatusHub({ onReconnected }))

    await waitFor(() => expect(result.current).toBe('connected'))

    act(() => lastConnection().handlers.reconnecting())
    expect(result.current).toBe('reconnecting')

    act(() => lastConnection().handlers.reconnected())

    expect(result.current).toBe('connected')
    expect(onReconnected).toHaveBeenCalledTimes(1)
  })

  it('reports a closed connection as disconnected', async () => {
    const { result } = renderHook(() => useVehicleStatusHub())
    await waitFor(() => expect(result.current).toBe('connected'))

    act(() => lastConnection().handlers.close())

    expect(result.current).toBe('disconnected')
  })

  it('stops the connection and drops its handlers on unmount', async () => {
    const rendered = renderHook(() => useVehicleStatusHub())
    await waitFor(() => expect(rendered.result.current).toBe('connected'))

    const connection = lastConnection()
    rendered.unmount()

    expect(connection.off).toHaveBeenCalledWith('VehicleStatusChanged')
    expect(connection.stop).toHaveBeenCalledTimes(1)
    expect(connection.handlers.VehicleStatusChanged).toBeUndefined()
  })

  it('survives a StrictMode double mount without leaking a live handler', async () => {
    const first = renderHook(() => useVehicleStatusHub())
    await waitFor(() => expect(harness.connections).toHaveLength(1))
    first.unmount()

    const second = renderHook(() => useVehicleStatusHub())
    await waitFor(() => expect(harness.connections).toHaveLength(2))

    expect(harness.connections[0].stop).toHaveBeenCalledTimes(1)

    // The first connection no longer holds a status handler.
    expect(harness.connections[0].handlers.VehicleStatusChanged).toBeUndefined()

    act(() => {
      harness.connections[1].handlers.VehicleStatusChanged()
    })

    second.unmount()
    expect(harness.connections[1].stop).toHaveBeenCalledTimes(1)
  })
})
