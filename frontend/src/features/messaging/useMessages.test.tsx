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

import { useMessages } from './useMessages'
import type { Message } from './types'

const harness = vi.hoisted(() => ({
  listMessages: vi.fn(),
  sendMessage: vi.fn(),
  markConversationAsRead: vi.fn(),
  client: {},
}))

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => harness.client,
}))

vi.mock('./api', () => ({
  listMessages: harness.listMessages,
  sendMessage: harness.sendMessage,
  markConversationAsRead:
    harness.markConversationAsRead,
}))

function createMessage(
  sequenceNumber: number,
): Message {
  return {
    id: `message-${sequenceNumber}`,
    conversationId: 'conversation-1',
    senderId: 'user-2',
    content: `Message ${sequenceNumber}`,
    createdAt: '2026-12-06T18:00:00Z',
    sequenceNumber,
  }
}

function createHistory(total: number): Message[] {
  return Array.from(
    { length: total },
    (_, index) => createMessage(index + 1),
  )
}

function mockHistory(history: Message[]) {
  harness.listMessages.mockImplementation(
    async (
      _client,
      _conversationId,
      { page, pageSize },
    ) => {
      const ordered = [...history].sort(
        (first, second) =>
          second.sequenceNumber
          - first.sequenceNumber,
      )

      const start = (page - 1) * pageSize

      return {
        items: ordered.slice(
          start,
          start + pageSize,
        ),
        page,
        pageSize,
        totalCount: history.length,
      }
    },
  )
}

describe('useMessages', () => {
  beforeEach(() => {
    vi.resetAllMocks()

    mockHistory(createHistory(100))
  })

  it('loads the latest messages in chronological order', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    expect(result.current.messages).toHaveLength(20)

    expect(
      result.current.messages[0].sequenceNumber,
    ).toBe(81)

    expect(
      result.current.messages[19].sequenceNumber,
    ).toBe(100)
  })

  it('loads older messages without duplicates', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    await act(async () => {
      await result.current.loadOlderMessages()
    })

    expect(result.current.messages).toHaveLength(40)

    expect(
      result.current.messages[0].sequenceNumber,
    ).toBe(61)

    const ids = result.current.messages.map(
      (message) => message.id,
    )

    expect(new Set(ids).size).toBe(40)
  })

  it('recovers all missed messages after a long disconnection', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    mockHistory(createHistory(145))

    await act(async () => {
      await result.current.reload()
    })

    const sequences = result.current.messages.map(
      (message) => message.sequenceNumber,
    )

    const recoveredSequences = sequences.filter(
      (sequence) => sequence >= 81,
    )

    expect(recoveredSequences).toEqual(
      Array.from(
        { length: 65 },
        (_, index) => index + 81,
      ),
    )

    expect(new Set(sequences).size).toBe(
      sequences.length,
    )
  })

  it('does not duplicate messages after repeated refreshes', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    await act(async () => {
      await result.current.reload()
      await result.current.reload()
    })

    expect(result.current.messages).toHaveLength(20)
  })

  it('rejects an empty message', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    await act(async () => {
      expect(
        await result.current.send('   '),
      ).toBe(false)
    })

    expect(harness.sendMessage).not.toHaveBeenCalled()
    expect(result.current.sendError).not.toBeNull()
  })

  it('rejects a message longer than 4000 characters', async () => {
    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false)
    })

    await act(async () => {
      expect(
        await result.current.send('a'.repeat(4001)),
      ).toBe(false)
    })

    expect(harness.sendMessage).not.toHaveBeenCalled()
    expect(result.current.sendError).not.toBeNull()
  })

  it('reports a history loading failure', async () => {
    harness.listMessages.mockRejectedValue(
      new Error('Network unavailable'),
    )

    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.loadError).not.toBeNull()
    })

    expect(result.current.isLoading).toBe(false)
  })

  it('recovers after a failed history request', async () => {
    harness.listMessages.mockRejectedValue(
      new Error('Network unavailable'),
    )

    const { result } = renderHook(
      () => useMessages('conversation-1'),
    )

    await waitFor(() => {
      expect(result.current.loadError).not.toBeNull()
    })

    mockHistory(createHistory(100))

    await act(async () => {
      await result.current.reload()
    })

    expect(result.current.loadError).toBeNull()
    expect(result.current.messages).toHaveLength(20)
  })
})