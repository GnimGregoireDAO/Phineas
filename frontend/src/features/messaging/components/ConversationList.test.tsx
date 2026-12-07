import {
  render,
  screen,
  fireEvent,
} from '@testing-library/react'

import { describe, expect, it, vi } from 'vitest'

import { ConversationList } from './ConversationList'
import { messagingMessages } from '../messages'
import type { Conversation } from '../types'

function createConversation(
  id: string,
  name: string,
  unreadCount: number,
): Conversation {
  return {
    id,
    recipientId: `user-${id}`,
    recipientDisplayName: name,
    createdAt: '2026-12-06T18:00:00Z',
    lastMessage: null,
    lastReadSequence: 0,
    unreadCount,
  }
}

function setup(
  overrides: Partial<
    React.ComponentProps<typeof ConversationList>
  > = {},
) {
  const props: React.ComponentProps<
    typeof ConversationList
  > = {
    resource: {
      status: 'ready',
      data: {
        items: [
          createConversation('1', 'Alice', 3),
          createConversation('2', 'Bob', 0),
        ],
        page: 1,
        pageSize: 20,
        totalCount: 2,
      },
    },

    currentUserId: 'current-user',
    selectedConversationId: '1',
    page: 1,
    totalPages: 1,
    onSelect: vi.fn(),
    onNewConversation: vi.fn(),
    onPageChange: vi.fn(),
    onRetry: vi.fn(),
    ...overrides,
  }

  return {
    ...render(<ConversationList {...props} />),
    props,
  }
}

describe('ConversationList', () => {
  it('renders conversations and unread counts', () => {
    setup()

    expect(
      screen.getByText('Alice'),
    ).toBeInTheDocument()

    expect(
      screen.getByText('Bob'),
    ).toBeInTheDocument()

    expect(
      screen.getByLabelText(
        messagingMessages.unreadMessages(3),
      ),
    ).toHaveTextContent('3')

    expect(
      screen.getByRole('button', {
        name: /Alice/,
      }),
    ).toHaveAttribute(
      'aria-pressed',
      'true',
    )
  })

  it('selects a conversation', () => {
    const { props } = setup()

    fireEvent.click(
      screen.getByRole('button', {
        name: /Bob/,
      }),
    )

    expect(props.onSelect)
      .toHaveBeenCalledWith('2')
  })

  it('opens the new conversation dialog', () => {
    const { props } = setup()

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.newConversation,
      }),
    )

    expect(props.onNewConversation)
      .toHaveBeenCalledTimes(1)
  })

  it('supports conversation pagination', () => {
    const { props } = setup({
      page: 1,
      totalPages: 3,
    })

    expect(
      screen.getByRole('button', {
        name: messagingMessages.previousPage,
      }),
    ).toBeDisabled()

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.nextPage,
      }),
    )

    expect(props.onPageChange)
      .toHaveBeenCalledWith(2)
  })

  it('displays an error and retries loading', () => {
    const { props } = setup({
      resource: {
        status: 'error',
        error: new Error('Network unavailable'),
      },
    })

    expect(
      screen.getByRole('alert'),
    ).toHaveTextContent(
      messagingMessages.loadConversationsFailed,
    )

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.retry,
      }),
    )

    expect(props.onRetry)
      .toHaveBeenCalledTimes(1)
  })
})
