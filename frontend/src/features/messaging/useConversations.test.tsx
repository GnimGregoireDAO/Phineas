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

import { useConversations } from './useConversations'

import type {
  Conversation,
  PagedConversations,
} from './types'

const harness = vi.hoisted(() => ({
  client: {},
  listConversations: vi.fn(),
  createConversation: vi.fn(),
}))

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => harness.client,
}))

vi.mock('./api', () => ({
  listConversations: harness.listConversations,
  createConversation: harness.createConversation,
}))

function createConversation(
  id: string,
): Conversation {
  return {
    id,
    recipientId: `user-${id}`,
    recipientDisplayName: `User ${id}`,
    createdAt: '2026-12-06T18:00:00Z',
    lastMessage: null,
    lastReadSequence: 0,
    unreadCount: 0,
  }
}

function createConversations(
  total: number,
): Conversation[] {
  return Array.from(
    { length: total },
    (_, index) =>
      createConversation(
        String(index + 1),
      ),
  )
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

function deferred<T>() {
  let resolve!: (value: T) => void

  const promise = new Promise<T>((complete) => {
    resolve = complete
  })

  return {
    promise,
    resolve,
  }
}

describe('useConversations', () => {
  beforeEach(() => {
    vi.resetAllMocks()

    mockConversations(
      createConversations(45),
    )
  })

  it('loads the first page of conversations', async () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    expect(result.current.conversations)
      .toHaveLength(20)

    expect(result.current.page).toBe(1)
    expect(result.current.totalCount).toBe(45)
    expect(result.current.totalPages).toBe(3)

    expect(harness.listConversations)
      .toHaveBeenCalledWith(
        harness.client,
        {
          page: 1,
          pageSize: 20,
        },
        expect.any(AbortSignal),
      )
  })

  it('supports an empty conversation list', async () => {
    mockConversations([])

    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    expect(result.current.conversations)
      .toEqual([])

    expect(result.current.totalCount).toBe(0)
    expect(result.current.totalPages).toBe(1)
  })

  it('loads another page of conversations', async () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    act(() => {
      result.current.setPage(2)
    })

    await waitFor(() => {
      expect(
        result.current.conversations[0]?.id,
      ).toBe('21')
    })

    expect(result.current.page).toBe(2)

    expect(result.current.conversations)
      .toHaveLength(20)
  })

  it('does not display previous page data while loading a new page', async () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    const request =
      deferred<PagedConversations>()

    harness.listConversations
      .mockReturnValueOnce(request.promise)

    act(() => {
      result.current.setPage(2)
    })

    expect(result.current.resource.status)
      .toBe('loading')

    expect(result.current.conversations)
      .toEqual([])

    await act(async () => {
      request.resolve({
        items: createConversations(45)
          .slice(20, 40),
        page: 2,
        pageSize: 20,
        totalCount: 45,
      })
    })

    expect(
      result.current.conversations[0]?.id,
    ).toBe('21')
  })

  it('selects and deselects a conversation', () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    act(() => {
      result.current.selectConversation('12')
    })

    expect(
      result.current.selectedConversationId,
    ).toBe('12')

    act(() => {
      result.current.selectConversation(null)
    })

    expect(
      result.current.selectedConversationId,
    ).toBeNull()
  })

  it('creates and selects a conversation', async () => {
    const conversation =
      createConversation('new')

    harness.createConversation
      .mockResolvedValue(conversation)

    const { result } = renderHook(
      () => useConversations(),
    )

    await act(async () => {
      expect(
        await result.current.startConversation(
          'user-new',
        ),
      ).toEqual(conversation)
    })

    expect(
      harness.createConversation,
    ).toHaveBeenCalledWith(
      harness.client,
      {
        recipientId: 'user-new',
      },
    )

    expect(
      result.current.selectedConversationId,
    ).toBe('new')

    expect(result.current.isCreating)
      .toBe(false)

    expect(result.current.creationError)
      .toBeNull()
  })

  it('returns to the first page after creating a conversation', async () => {
    harness.createConversation
      .mockResolvedValue(
        createConversation('new'),
      )

    const { result } = renderHook(
      () => useConversations(),
    )

    act(() => {
      result.current.setPage(3)
    })

    await waitFor(() => {
      expect(
        result.current.conversations[0]?.id,
      ).toBe('41')
    })

    await act(async () => {
      await result.current.startConversation(
        'user-new',
      )
    })

    expect(result.current.page).toBe(1)

    await waitFor(() => {
      expect(
        result.current.conversations[0]?.id,
      ).toBe('1')
    })
  })

  it('prevents simultaneous conversation creation requests', async () => {
    const request =
      deferred<Conversation>()

    harness.createConversation
      .mockReturnValue(request.promise)

    const { result } = renderHook(
      () => useConversations(),
    )

    let firstRequest!: Promise<Conversation | null>

    act(() => {
      firstRequest =
        result.current.startConversation(
          'user-new',
        )
    })

    expect(result.current.isCreating)
      .toBe(true)

    await act(async () => {
      expect(
        await result.current.startConversation(
          'user-new',
        ),
      ).toBeNull()
    })

    expect(harness.createConversation)
      .toHaveBeenCalledTimes(1)

    await act(async () => {
      request.resolve(
        createConversation('new'),
      )

      await firstRequest
    })

    expect(result.current.isCreating)
      .toBe(false)
  })

  it('reports and clears a conversation creation error', async () => {
    const error =
      new Error('Recipient unavailable')

    harness.createConversation
      .mockRejectedValue(error)

    const { result } = renderHook(
      () => useConversations(),
    )

    await act(async () => {
      expect(
        await result.current.startConversation(
          'user-new',
        ),
      ).toBeNull()
    })

    expect(result.current.creationError)
      .toBe(error)

    expect(result.current.isCreating)
      .toBe(false)

    expect(
      result.current.selectedConversationId,
    ).toBeNull()

    act(() => {
      result.current.clearCreationError()
    })

    expect(result.current.creationError)
      .toBeNull()
  })

  it('recovers from a conversation loading error', async () => {
    harness.listConversations
      .mockRejectedValueOnce(
        new Error('Network unavailable'),
      )

    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('error')
    })

    act(() => {
      result.current.reload()
    })

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    expect(result.current.conversations)
      .toHaveLength(20)
  })

  it('keeps existing conversations visible during a refresh', async () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    const request =
      deferred<PagedConversations>()

    harness.listConversations
      .mockReturnValueOnce(request.promise)

    act(() => {
      result.current.reload()
    })

    expect(result.current.resource.status)
      .toBe('ready')

    expect(
      result.current.resource.isRefreshing,
    ).toBe(true)

    expect(result.current.conversations)
      .toHaveLength(20)

    await act(async () => {
      request.resolve({
        items: [
          createConversation('updated'),
        ],
        page: 1,
        pageSize: 20,
        totalCount: 1,
      })
    })

    expect(
      result.current.conversations[0]?.id,
    ).toBe('updated')

    expect(
      result.current.resource.isRefreshing,
    ).toBe(false)
  })

  it('groups simultaneous refresh requests', async () => {
    const { result } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(result.current.resource.status)
        .toBe('ready')
    })

    harness.listConversations.mockClear()

    const request =
      deferred<PagedConversations>()

    harness.listConversations
      .mockReturnValueOnce(request.promise)

    act(() => {
      result.current.reload()
      result.current.reload()
      result.current.reload()
      result.current.reload()
    })

    expect(harness.listConversations)
      .toHaveBeenCalledTimes(1)

    await act(async () => {
      request.resolve({
        items: createConversations(20),
        page: 1,
        pageSize: 20,
        totalCount: 45,
      })
    })

    await waitFor(() => {
      expect(harness.listConversations)
        .toHaveBeenCalledTimes(2)

      expect(
        result.current.resource.isRefreshing,
      ).toBe(false)
    })
  })

  it('cancels the pending request on unmount', async () => {
    const request =
      deferred<PagedConversations>()

    harness.listConversations
      .mockReturnValue(request.promise)

    const { unmount } = renderHook(
      () => useConversations(),
    )

    await waitFor(() => {
      expect(harness.listConversations)
        .toHaveBeenCalled()
    })

    const signal = harness.listConversations.mock
      .calls[0][2] as AbortSignal

    expect(signal.aborted).toBe(false)

    unmount()

    expect(signal.aborted).toBe(true)
  })
})
