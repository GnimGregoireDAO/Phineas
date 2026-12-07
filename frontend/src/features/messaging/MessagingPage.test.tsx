import {
  act,
  render,
  screen,
  fireEvent,
  waitFor,
} from '@testing-library/react'

import {
  beforeEach,
  afterEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import MessagingPage from './MessagingPage'

import {
  MessagingContext,
  type MessagingContextValue,
} from './messagingContext'

import {
  CurrentProfileContext,
} from '../auth/currentProfile'

import { messagingMessages } from './messages'

import type {
  Conversation,
  Message,
  PagedMessages,
} from './types'

const harness = vi.hoisted(() => ({
  client: {},
  listConversations: vi.fn(),
  getConversation: vi.fn(),
  listMessages: vi.fn(),
  sendMessage: vi.fn(),
  markConversationAsRead: vi.fn(),
  createConversation: vi.fn(),
  listMessagingUsers: vi.fn(),
  refresh: vi.fn(),
  reconnect: vi.fn(),
}))

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => harness.client,
}))

vi.mock('./api', () => ({
  listConversations: harness.listConversations,
  getConversation: harness.getConversation,
  listMessages: harness.listMessages,
  sendMessage: harness.sendMessage,
  markConversationAsRead:
    harness.markConversationAsRead,
  createConversation: harness.createConversation,
  listMessagingUsers: harness.listMessagingUsers,
}))

function createConversation(
  id: string,
  name: string,
): Conversation {
  return {
    id,
    recipientId: `user-${id}`,
    recipientDisplayName: name,
    createdAt: '2026-12-06T18:00:00Z',
    lastMessage: null,
    lastReadSequence: 0,
    unreadCount: 1,
  }
}

function createMessage(
  conversationId: string,
  sequenceNumber: number,
  content: string,
  senderId = 'user-2',
): Message {
  return {
    id: `${conversationId}-${sequenceNumber}`,
    conversationId,
    senderId,
    content,
    createdAt: '2026-12-06T18:00:00Z',
    sequenceNumber,
  }
}

const alice = createConversation(
  'conversation-1',
  'Alice',
)

const bob = createConversation(
  'conversation-2',
  'Bob',
)

const aliceMessage = createMessage(
  alice.id,
  1,
  'Bonjour de Alice',
)

const bobMessage = createMessage(
  bob.id,
  1,
  'Bonjour de Bob',
)

function pagedMessages(
  messages: Message[],
): PagedMessages {
  return {
    items: [...messages].sort(
      (first, second) =>
        second.sequenceNumber
        - first.sequenceNumber,
    ),
    page: 1,
    pageSize: 20,
    totalCount: messages.length,
  }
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

function setup(
  overrides: Partial<MessagingContextValue> = {},
) {
  let messaging: MessagingContextValue = {
    connectionState: 'connected',
    unreadCount: 2,
    revision: 0,
    messageRevision: 0,
    refresh: harness.refresh,
    reconnect: harness.reconnect,
    ...overrides,
  }

  function createPage() {
    return (
      <CurrentProfileContext.Provider
        value={{
          state: {
            status: 'ready',
            profile: {
              id: 'current-user',
              email: 'user@test.local',
              displayName: 'Current User',
              isActive: true,
              roles: ['Director'],
            },
          },
          reload: vi.fn(),
        }}
      >
        <MessagingContext.Provider
          value={messaging}
        >
          <MessagingPage />
        </MessagingContext.Provider>
      </CurrentProfileContext.Provider>
    )
  }

  const rendered = render(createPage())

  function updateMessaging(
    changes: Partial<MessagingContextValue>,
  ) {
    messaging = {
      ...messaging,
      ...changes,
    }

    rendered.rerender(createPage())
  }

  return {
    ...rendered,
    updateMessaging,
  }
}

async function selectAlice() {
  fireEvent.click(
    await screen.findByRole('button', {
      name: /Alice/,
    }),
  )

  await screen.findByText(
    aliceMessage.content,
  )

  await waitFor(() => {
    expect(
      screen.getByRole('textbox'),
    ).toBeEnabled()
  })
}

function setVisibility(
  visibility: DocumentVisibilityState,
) {
  vi.spyOn(
    document,
    'visibilityState',
    'get',
  ).mockReturnValue(visibility)
}

describe('MessagingPage', () => {
  beforeEach(() => {
    vi.resetAllMocks()

    setVisibility('visible')

    harness.listConversations.mockResolvedValue({
      items: [alice, bob],
      page: 1,
      pageSize: 20,
      totalCount: 2,
    })

    harness.getConversation.mockImplementation(
      async (_client, conversationId) =>
        conversationId === alice.id
          ? alice
          : bob,
    )

    harness.listMessages.mockImplementation(
      async (_client, conversationId) =>
        pagedMessages(
          conversationId === alice.id
            ? [aliceMessage]
            : [bobMessage],
        ),
    )

    harness.markConversationAsRead
      .mockImplementation(
        async (
          _client,
          conversationId,
          input,
        ) => ({
          conversationId,
          lastReadSequence:
            input.lastReadSequence,
        }),
      )
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('displays the available conversations', async () => {
    setup()

    expect(
      screen.getByRole('heading', {
        name: messagingMessages.title,
      }),
    ).toBeInTheDocument()

    expect(
      await screen.findByRole('button', {
        name: /Alice/,
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByRole('button', {
        name: /Bob/,
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByText(
        messagingMessages.selectConversation,
      ),
    ).toBeInTheDocument()
  })

  it('loads the history of the selected conversation', async () => {
    setup()

    await selectAlice()

    expect(
      screen.getByText(aliceMessage.content),
    ).toBeInTheDocument()

    expect(
      screen.queryByText(bobMessage.content),
    ).not.toBeInTheDocument()

    expect(
      harness.getConversation,
    ).toHaveBeenCalledWith(
      harness.client,
      alice.id,
      expect.any(AbortSignal),
    )

    expect(
      harness.listMessages,
    ).toHaveBeenCalledWith(
      harness.client,
      alice.id,
      {
        page: 1,
        pageSize: 20,
      },
      expect.any(AbortSignal),
    )
  })

  it('sends a message and refreshes the messaging state', async () => {
    const sentMessage = createMessage(
      alice.id,
      2,
      'Ma réponse',
      'current-user',
    )

    harness.sendMessage.mockImplementation(
      async () => {
        harness.listMessages.mockResolvedValue(
          pagedMessages([
            aliceMessage,
            sentMessage,
          ]),
        )

        return sentMessage
      },
    )

    setup()

    await selectAlice()

    await waitFor(() => {
      expect(harness.refresh)
        .toHaveBeenCalled()
    })

    harness.refresh.mockClear()

    fireEvent.change(
      screen.getByRole('textbox'),
      {
        target: { value: 'Ma réponse' },
      },
    )

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    )

    expect(
      await screen.findByText('Ma réponse'),
    ).toBeInTheDocument()

    expect(harness.sendMessage)
      .toHaveBeenCalledWith(
        harness.client,
        alice.id,
        {
          content: 'Ma réponse',
        },
      )

    await waitFor(() => {
      expect(
        screen.getByRole('textbox'),
      ).toHaveValue('')

      expect(harness.refresh)
        .toHaveBeenCalled()
    })
  })

  it('preserves the draft after a failed send', async () => {
    harness.sendMessage.mockRejectedValue(
      new Error('Network unavailable'),
    )

    setup()

    await selectAlice()

    fireEvent.change(
      screen.getByRole('textbox'),
      {
        target: {
          value: 'Message à conserver',
        },
      },
    )

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    )

    expect(
      await screen.findByText(
        messagingMessages.sendFailed,
      ),
    ).toBeInTheDocument()

    expect(
      screen.getByRole('textbox'),
    ).toHaveValue('Message à conserver')

    expect(
      screen.getByText(
        messagingMessages.retrySendWarning,
      ),
    ).toBeInTheDocument()
  })

  it('marks messages as read when the conversation is visible', async () => {
    setup()

    await selectAlice()

    await waitFor(() => {
      expect(
        harness.markConversationAsRead,
      ).toHaveBeenCalledWith(
        harness.client,
        alice.id,
        {
          lastReadSequence: 1,
        },
      )

      expect(harness.refresh)
        .toHaveBeenCalled()
    })

    expect(
      harness.markConversationAsRead,
    ).toHaveBeenCalledTimes(1)
  })

  it('does not mark messages as read while the tab is hidden', async () => {
    setVisibility('hidden')

    setup()

    await selectAlice()

    expect(
      harness.markConversationAsRead,
    ).not.toHaveBeenCalled()
  })

  it('marks messages as read when the tab becomes visible', async () => {
    setVisibility('hidden')

    setup()

    await selectAlice()

    expect(
      harness.markConversationAsRead,
    ).not.toHaveBeenCalled()

    act(() => {
      setVisibility('visible')

      document.dispatchEvent(
        new Event('visibilitychange'),
      )
    })

    await waitFor(() => {
      expect(
        harness.markConversationAsRead,
      ).toHaveBeenCalledWith(
        harness.client,
        alice.id,
        {
          lastReadSequence: 1,
        },
      )
    })
  })

  it('reloads the conversation after a messaging revision', async () => {
    const { updateMessaging } = setup()

    await selectAlice()

    const newMessage = createMessage(
      alice.id,
      2,
      'Nouveau message reçu',
    )

    harness.listMessages.mockResolvedValue(
      pagedMessages([
        aliceMessage,
        newMessage,
      ]),
    )

    updateMessaging({
      revision: 1,
      messageRevision: 1,
    })

    expect(
      await screen.findByText(
        newMessage.content,
      ),
    ).toBeInTheDocument()

    await waitFor(() => {
      expect(
        harness.markConversationAsRead,
      ).toHaveBeenCalledWith(
        harness.client,
        alice.id,
        {
          lastReadSequence: 2,
        },
      )
    })
  })

  it('displays an offline warning when disconnected', async () => {
    setup({
      connectionState: 'disconnected',
    })

    expect(
      screen.getByText(
        messagingMessages.offline,
      ),
    ).toBeInTheDocument()

    expect(
      screen.getByText(
        messagingMessages.disconnected,
      ),
    ).toBeInTheDocument()

    await screen.findByRole('button', {
      name: /Alice/,
    })
  })

  it('supports manual reconnection', async () => {
    setup({
      connectionState: 'disconnected',
    })

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.reconnect,
      }),
    )

    expect(harness.reconnect)
      .toHaveBeenCalledTimes(1)

    await screen.findByRole('button', {
      name: /Alice/,
    })
  })

  it('isolates conversation history when switching during a pending request', async () => {
    const pendingHistory =
      deferred<PagedMessages>()

    harness.listMessages.mockImplementation(
      async (_client, conversationId) =>
        conversationId === alice.id
          ? pendingHistory.promise
          : pagedMessages([bobMessage]),
    )

    setup()

    fireEvent.click(
      await screen.findByRole('button', {
        name: /Alice/,
      }),
    )

    await waitFor(() => {
      expect(
        harness.listMessages,
      ).toHaveBeenCalledWith(
        harness.client,
        alice.id,
        expect.any(Object),
        expect.any(AbortSignal),
      )
    })

    const aliceRequest =
      harness.listMessages.mock.calls.find(
        (call) => call[1] === alice.id,
      )

    const signal =
      aliceRequest?.[3] as AbortSignal

    fireEvent.click(
      screen.getByRole('button', {
        name: /Bob/,
      }),
    )

    expect(
      await screen.findByText(
        bobMessage.content,
      ),
    ).toBeInTheDocument()

    expect(signal.aborted).toBe(true)

    await act(async () => {
      pendingHistory.resolve(
        pagedMessages([aliceMessage]),
      )
    })

    expect(
      screen.queryByText(aliceMessage.content),
    ).not.toBeInTheDocument()

    expect(
      screen.getByText(bobMessage.content),
    ).toBeInTheDocument()
  })

  it('supports retrying a failed read confirmation', async () => {
    harness.markConversationAsRead
      .mockRejectedValueOnce(
        new Error('Network unavailable'),
      )

    setup()

    await selectAlice()

    expect(
      await screen.findByText(
        messagingMessages.markAsReadFailed,
      ),
    ).toBeInTheDocument()

    expect(
      harness.markConversationAsRead,
    ).toHaveBeenCalledTimes(1)

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.retry,
      }),
    )

    await waitFor(() => {
      expect(
        harness.markConversationAsRead,
      ).toHaveBeenCalledTimes(2)

      expect(
        screen.queryByText(
          messagingMessages.markAsReadFailed,
        ),
      ).not.toBeInTheDocument()

      expect(harness.refresh)
        .toHaveBeenCalled()
    })
  })
})
