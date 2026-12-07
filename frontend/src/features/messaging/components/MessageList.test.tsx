import {
  render,
  screen,
  fireEvent,
} from '@testing-library/react'

import { describe, expect, it, vi } from 'vitest'

import { MessageList } from './MessageList'
import { messagingMessages } from '../messages'
import type { Message } from '../types'

function createMessage(
  sequenceNumber: number,
  senderId: string,
  content: string,
): Message {
  return {
    id: `message-${sequenceNumber}`,
    conversationId: 'conversation-1',
    senderId,
    content,
    createdAt: '2026-12-06T18:00:00Z',
    sequenceNumber,
  }
}

function setup(
  overrides: Partial<
    React.ComponentProps<typeof MessageList>
  > = {},
) {
  const props = {
    messages: [],
    currentUserId: 'user-1',
    recipientDisplayName: 'Alice',
    isLoading: false,
    error: null,
    hasOlderMessages: false,
    onLoadOlder: vi.fn(),
    onRetry: vi.fn(),
    ...overrides,
  }

  return {
    ...render(<MessageList {...props} />),
    props,
  }
}

describe('MessageList', () => {
  it('displays an empty conversation', () => {
    setup()

    expect(
      screen.getByText(
        messagingMessages.noMessages,
      ),
    ).toBeInTheDocument()
  })

  it('displays the loading state', () => {
    setup({
      isLoading: true,
    })

    expect(
      screen.getByRole('status'),
    ).toHaveTextContent(
      messagingMessages.loadingMessages,
    )
  })

  it('renders sent and received messages as plain text', () => {
    const content = '<img src=x onerror=alert(1)>'

    const { container } = setup({
      messages: [
        createMessage(
          1,
          'user-1',
          'Bonjour',
        ),
        createMessage(
          2,
          'user-2',
          content,
        ),
      ],
    })

    expect(
      screen.getByText('Bonjour'),
    ).toBeInTheDocument()

    expect(
      screen.getByText(content),
    ).toBeInTheDocument()

    expect(
      container.querySelector('img'),
    ).toBeNull()

    expect(
      container.querySelector('.is-own'),
    ).not.toBeNull()

    expect(
      container.querySelector('.is-received'),
    ).not.toBeNull()
  })

  it('requests older messages', () => {
    const { props } = setup({
      hasOlderMessages: true,
    })

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.loadOlderMessages,
      }),
    )

    expect(props.onLoadOlder)
      .toHaveBeenCalledTimes(1)
  })

  it('displays a loading error and supports retry', () => {
    const { props } = setup({
      error: new Error('Network unavailable'),
    })

    expect(
      screen.getByRole('alert'),
    ).toHaveTextContent(
      messagingMessages.loadMessagesFailed,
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
