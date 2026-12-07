import { useEffect, useRef } from 'react'
import { currentLanguage } from '../../../i18n'
import { messagingMessages } from '../messages'
import type { Message } from '../types'
import { MessageBubble } from './MessageBubble'

interface MessageListProps {
  messages: Message[]
  currentUserId: string
  recipientDisplayName: string
  isLoading: boolean
  error: Error | null
  hasOlderMessages: boolean
  onLoadOlder: () => void
  onRetry: () => void
}

function getDayLabel(date: string): string {
  const messageDate = new Date(date)
  const today = new Date()
  const yesterday = new Date()

  yesterday.setDate(today.getDate() - 1)

  if (messageDate.toDateString() === today.toDateString()) {
    return messagingMessages.today
  }

  if (messageDate.toDateString() === yesterday.toDateString()) {
    return messagingMessages.yesterday
  }

  return new Intl.DateTimeFormat(currentLanguage(), {
    dateStyle: 'long',
  }).format(messageDate)
}

export function MessageList({
  messages,
  currentUserId,
  recipientDisplayName,
  isLoading,
  error,
  hasOlderMessages,
  onLoadOlder,
  onRetry,
}: MessageListProps) {
  const containerRef = useRef<HTMLDivElement>(null)

  const previousLastId = useRef<string | null>(null)

  const previousScrollHeight = useRef<number | null>(null)

  const lastMessageId =
    messages[messages.length - 1]?.id ?? null

  useEffect(() => {
    const container = containerRef.current

    if (!container) {
      return
    }

    if (previousScrollHeight.current !== null && !isLoading) {
      container.scrollTop +=
        container.scrollHeight - previousScrollHeight.current

      previousScrollHeight.current = null
    } else if (
      previousScrollHeight.current === null
      && lastMessageId !== previousLastId.current
    ) {
      container.scrollTop = container.scrollHeight
    }

    previousLastId.current = lastMessageId
  }, [messages.length, lastMessageId, isLoading])

  function handleLoadOlder() {
    previousScrollHeight.current =
      containerRef.current?.scrollHeight ?? null

    onLoadOlder()
  }

  return (
    <div
      ref={containerRef}
      className="messaging-message-list"
      aria-label={messagingMessages.privateConversation}
      aria-busy={isLoading}
    >
      {hasOlderMessages && (
        <button
          type="button"
          className="messaging-load-older"
          disabled={isLoading}
          onClick={handleLoadOlder}
        >
          {messagingMessages.loadOlderMessages}
        </button>
      )}

      {isLoading && (
        <p className="messaging-state" role="status">
          {messagingMessages.loadingMessages}
        </p>
      )}

      {error && (
        <div className="messaging-state" role="alert">
          <p>{messagingMessages.loadMessagesFailed}</p>

          <button type="button" onClick={onRetry}>
            {messagingMessages.retry}
          </button>
        </div>
      )}

      {!isLoading && !error && messages.length === 0 && (
        <p className="messaging-state">
          {messagingMessages.noMessages}
        </p>
      )}

      {messages.map((message, index) => {
        const previousMessage = messages[index - 1]

        const showDate =
          !previousMessage
          || new Date(previousMessage.createdAt).toDateString()
            !== new Date(message.createdAt).toDateString()

        return (
          <div
            key={message.id}
            className="messaging-message-entry"
          >
            {showDate && (
              <div className="messaging-date-separator">
                <span>{getDayLabel(message.createdAt)}</span>
              </div>
            )}

            <MessageBubble
              message={message}
              currentUserId={currentUserId}
              recipientDisplayName={recipientDisplayName}
            />
          </div>
        )
      })}
    </div>
  )
}