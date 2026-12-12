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

import type { ReactNode } from 'react'

import { MessagingProvider } from './MessagingProvider'
import { useMessaging } from './messagingContext'

import type {
  Conversation,
  MessagingConnectionStatus,
} from './types'

const harness = vi.hoisted(() => ({
  client: {},
  listConversations: vi.fn(),
  useMessagingHub: vi.fn(),
  reconnect: vi.fn(),
}))

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => harness.client,
}))

vi.mock('./api', () => ({
  listConversations: harness.listConversations,
}))

vi.mock('./useMessagingHub', () => ({
  useMessagingHub: harness.useMessagingHub,
}))

function wrapper({
  children,
}: {
  children: ReactNode
}) {
  return (
    <MessagingProvider>
      {children}
    </MessagingProvider>
  )
}

function createConversation(
  id: string,
  unreadCount: number,
): Conversation {
  return {
    id,
    recipientId: `user-${id}`,
    recipientDisplayName: `User ${id}`,
    createdAt: '2026-12-06T18:00:00Z',
    lastMessage: null,
    lastReadSequence: 0,
    unreadCount,
  }
}

function mockConversations(
  conversations: Conversation[],
) {
  harness.listConversations.mockImplementation(
    async (
      _client,
      { page, pageSize },
    ) => {
      const start = (page - 1) * pageSize

      return {
        items: conversations.slice(
          start,
          start + pageSize,
        ),
        page,
        pageSize,
        totalCount: conversations.length,
      }
    },
  )
}

function hubOptions() {
  const calls =
    harness.useMessagingHub.mock.calls

  return calls[calls.length - 1][0]
}

describe('MessagingProvider', () => {
  beforeEach(() => {
    vi.resetAllMocks()

    harness.useMessagingHub.mockReturnValue({
      connectionState:
        'connected' as MessagingConnectionStatus,

      reconnect: harness.reconnect,
    })

    mockConversations([
      createConversation('1', 3),
      createConversation('2', 5),
      createConversation('3', 0),
    ])
  })

  it('calculates the total unread message count', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })
  })

  it('returns zero when there are no conversations', async () => {
    mockConversations([])

    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(0)
    })
  })

  it('counts unread messages across multiple pages', async () => {
    mockConversations(
      Array.from(
        { length: 205 },
        (_, index) =>
          createConversation(
            String(index + 1),
            2,
          ),
      ),
    )

    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(410)
    })

    expect(
      harness.listConversations,
    ).toHaveBeenCalledTimes(3)
  })

  it('refreshes the unread count when a message is received', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    mockConversations([
      createConversation('1', 4),
      createConversation('2', 5),
    ])

    act(() => {
      hubOptions().onMessageReceived({
        messageId: 'message-1',
        conversationId: '1',
        sequenceNumber: 10,
      })
    })

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(9)
    })

    expect(result.current.revision).toBe(1)

    expect(
      result.current.messageRevision,
    ).toBe(1)
  })

  it('refreshes conversations after a conversation is created', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    act(() => {
      hubOptions().onConversationCreated({
        conversationId: '4',
      })
    })

    await waitFor(() => {
      expect(result.current.revision).toBe(1)
    })

    expect(
      result.current.messageRevision,
    ).toBe(0)
  })

  it('updates the unread count after a read confirmation', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    mockConversations([
      createConversation('1', 0),
      createConversation('2', 5),
    ])

    act(() => {
      hubOptions().onReadStateUpdated({
        conversationId: '1',
        lastReadSequence: 10,
      })
    })

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(5)
    })
  })

  it('synchronizes conversations and messages after reconnecting', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    mockConversations([
      createConversation('1', 15),
      createConversation('2', 10),
    ])

    act(() => {
      hubOptions().onReconnected()
    })

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(25)
    })

    expect(result.current.revision).toBe(1)

    expect(
      result.current.messageRevision,
    ).toBe(1)
  })

  it('groups multiple notifications into one refresh', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    harness.listConversations.mockClear()

    act(() => {
      for (let index = 1; index <= 5; index++) {
        hubOptions().onMessageReceived({
          messageId: `message-${index}`,
          conversationId: '1',
          sequenceNumber: index,
        })
      }
    })

    await waitFor(() => {
      expect(result.current.revision).toBe(1)

      expect(
        harness.listConversations,
      ).toHaveBeenCalledTimes(1)
    })

    expect(
      result.current.messageRevision,
    ).toBe(1)
  })

  it('supports manual refresh', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    mockConversations([
      createConversation('1', 12),
    ])

    act(() => {
      result.current.refresh()
    })

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(12)
    })
  })

  it('reports an unavailable unread count after an API failure', async () => {
    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(result.current.unreadCount).toBe(8)
    })

    harness.listConversations.mockRejectedValue(
      new Error('Network unavailable'),
    )

    act(() => {
      result.current.refresh()
    })

    await waitFor(() => {
      expect(result.current.unreadCount).toBeNull()
    })
  })

  it('exposes the connection state and reconnect action', () => {
    harness.useMessagingHub.mockReturnValue({
      connectionState: 'disconnected',
      reconnect: harness.reconnect,
    })

    const { result } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    expect(
      result.current.connectionState,
    ).toBe('disconnected')

    act(() => {
      result.current.reconnect()
    })

    expect(harness.reconnect)
      .toHaveBeenCalledTimes(1)
  })

  it('cancels a pending history request on unmount', async () => {
    harness.listConversations.mockImplementation(
      () => new Promise(() => {}),
    )

    const { unmount } = renderHook(
      () => useMessaging(),
      { wrapper },
    )

    await waitFor(() => {
      expect(
        harness.listConversations,
      ).toHaveBeenCalled()
    })

    const signal = harness.listConversations.mock
      .calls[0][2] as AbortSignal

    expect(signal.aborted).toBe(false)

    unmount()

    expect(signal.aborted).toBe(true)
  })
})
