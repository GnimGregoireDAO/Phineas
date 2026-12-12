import {
  act,
  renderHook,
  waitFor,
} from '@testing-library/react'

import {
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import { useMessagingHub } from './useMessagingHub'
import { messagingHubUrl } from './hubConfig'

const harness = vi.hoisted(() => {
  const events = new Map<
    string,
    (event: unknown) => void
  >()

  const connection = {
    on: vi.fn(
      (
        name: string,
        handler: (event: unknown) => void,
      ) => {
        events.set(name, handler)
      },
    ),

    off: vi.fn((name: string) => {
      events.delete(name)
    }),

    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),

    start: vi.fn(),
    stop: vi.fn(),
  }

  const builder = {
    withUrl: vi.fn(),
    withAutomaticReconnect: vi.fn(),
    build: vi.fn(),
  }

  return {
    events,
    connection,
    builder,
    getToken: vi.fn(),
  }
})

vi.mock('@clerk/react', () => ({
  useAuth: () => ({
    getToken: harness.getToken,
  }),
}))

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    constructor() {
      return harness.builder
    }
  },
}))

describe('useMessagingHub', () => {
  beforeEach(() => {
    vi.clearAllMocks()

    harness.events.clear()

    harness.getToken.mockResolvedValue(
      'clerk-test-token',
    )

    harness.connection.start.mockResolvedValue(
      undefined,
    )

    harness.connection.stop.mockResolvedValue(
      undefined,
    )

    harness.builder.withUrl.mockReturnValue(
      harness.builder,
    )

    harness.builder.withAutomaticReconnect
      .mockReturnValue(harness.builder)

    harness.builder.build.mockReturnValue(
      harness.connection,
    )
  })

  it('connects to the messaging hub', async () => {
    const { result } = renderHook(
      () => useMessagingHub(),
    )

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('connected')
    })

    expect(
      harness.builder.withUrl,
    ).toHaveBeenCalledWith(
      messagingHubUrl(),
      expect.objectContaining({
        accessTokenFactory: expect.any(Function),
      }),
    )

    expect(
      harness.builder.withAutomaticReconnect,
    ).toHaveBeenCalled()

    expect(
      harness.connection.start,
    ).toHaveBeenCalledTimes(1)
  })

  it('uses the Clerk authentication token', async () => {
    renderHook(() => useMessagingHub())

    const options =
      harness.builder.withUrl.mock.calls[0][1]

    expect(
      await options.accessTokenFactory(),
    ).toBe('clerk-test-token')
  })

  it('rejects a missing authentication token', async () => {
    harness.getToken.mockResolvedValue(null)

    renderHook(() => useMessagingHub())

    const options =
      harness.builder.withUrl.mock.calls[0][1]

    await expect(
      options.accessTokenFactory(),
    ).rejects.toThrow(
      'Missing authentication token.',
    )
  })

  it('handles MessageReceived events', async () => {
    const onMessageReceived = vi.fn()

    renderHook(() =>
      useMessagingHub({
        onMessageReceived,
      }),
    )

    const event = {
      messageId: 'message-1',
      conversationId: 'conversation-1',
      sequenceNumber: 12,
    }

    await act(async () => {
      harness.events
        .get('MessageReceived')?.(event)
    })

    expect(onMessageReceived)
      .toHaveBeenCalledWith(event)
  })

  it('handles ConversationCreated events', async () => {
    const onConversationCreated = vi.fn()

    renderHook(() =>
      useMessagingHub({
        onConversationCreated,
      }),
    )

    const event = {
      conversationId: 'conversation-1',
    }

    await act(async () => {
      harness.events
        .get('ConversationCreated')?.(event)
    })

    expect(onConversationCreated)
      .toHaveBeenCalledWith(event)
  })

  it('handles ReadStateUpdated events', async () => {
    const onReadStateUpdated = vi.fn()

    renderHook(() =>
      useMessagingHub({
        onReadStateUpdated,
      }),
    )

    const event = {
      conversationId: 'conversation-1',
      lastReadSequence: 12,
    }

    await act(async () => {
      harness.events
        .get('ReadStateUpdated')?.(event)
    })

    expect(onReadStateUpdated)
      .toHaveBeenCalledWith(event)
  })

  it('notifies when the initial connection succeeds', async () => {
    const onConnected = vi.fn()

    renderHook(() =>
      useMessagingHub({
        onConnected,
      }),
    )

    await waitFor(() => {
      expect(onConnected)
        .toHaveBeenCalledTimes(1)
    })
  })

  it('reports reconnection and synchronizes after reconnecting', async () => {
    const onReconnected = vi.fn()

    const { result } = renderHook(() =>
      useMessagingHub({
        onReconnected,
      }),
    )

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('connected')
    })

    act(() => {
      harness.connection
        .onreconnecting.mock.calls[0][0]()
    })

    expect(
      result.current.connectionState,
    ).toBe('reconnecting')

    act(() => {
      harness.connection
        .onreconnected.mock.calls[0][0]()
    })

    expect(
      result.current.connectionState,
    ).toBe('connected')

    expect(onReconnected)
      .toHaveBeenCalledTimes(1)
  })

  it('reports a disconnected connection', async () => {
    const { result } = renderHook(
      () => useMessagingHub(),
    )

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('connected')
    })

    act(() => {
      harness.connection
        .onclose.mock.calls[0][0]()
    })

    expect(
      result.current.connectionState,
    ).toBe('disconnected')
  })

  it('supports manual reconnection after a failed start', async () => {
    harness.connection.start.mockRejectedValueOnce(
      new Error('Network unavailable'),
    )

    const { result } = renderHook(
      () => useMessagingHub(),
    )

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('disconnected')
    })

    act(() => {
      result.current.reconnect()
    })

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('connected')
    })

    expect(
      harness.connection.start,
    ).toHaveBeenCalledTimes(2)
  })

  it('removes event handlers and stops the connection on unmount', async () => {
    const { result, unmount } = renderHook(
      () => useMessagingHub(),
    )

    await waitFor(() => {
      expect(
        result.current.connectionState,
      ).toBe('connected')
    })

    unmount()

    expect(harness.connection.off)
      .toHaveBeenCalledWith('MessageReceived')

    expect(harness.connection.off)
      .toHaveBeenCalledWith('ConversationCreated')

    expect(harness.connection.off)
      .toHaveBeenCalledWith('ReadStateUpdated')

    expect(harness.connection.stop)
      .toHaveBeenCalledTimes(1)
  })
})