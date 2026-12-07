import { useEffect, useRef } from 'react'
import { CallHistoryEntry } from '../../calling/CallHistoryEntry'
import { callingMessages } from '../../calling/messages'
import type { CallHistoryResponse } from '../../calling/types'
import { currentLanguage } from '../../../i18n'
import { messagingMessages } from '../messages'
import type { Message } from '../types'
import { MessageBubble } from './MessageBubble'

interface MessageListProps {
  messages: Message[]
  calls?: CallHistoryResponse[]
  onLoadOlderCalls?: () => void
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
  calls = [],
  onLoadOlderCalls,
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

  const entries = [
    ...messages.map((message) => ({ kind: 'message' as const, item: message })),
    ...calls.map((call) => ({ kind: 'call' as const, item: call })),
  ].sort((left, right) => Date.parse(left.item.createdAt) - Date.parse(right.item.createdAt))
  const lastMessageId = entries.at(-1)?.item.id ?? null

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

      {onLoadOlderCalls && <button type="button" className="messaging-load-older" onClick={onLoadOlderCalls}>
        {callingMessages.olderCalls}
      </button>}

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

      {!isLoading && !error && entries.length === 0 && (
        <p className="messaging-state">
          {messagingMessages.noMessages}
        </p>
      )}

      {entries.map(({ item, kind }, index) => {
        const previousMessage = entries[index - 1]?.item

        const showDate =
          !previousMessage
          || new Date(previousMessage.createdAt).toDateString()
            !== new Date(item.createdAt).toDateString()

        return (
          <div
            key={kind + item.id}
            className="messaging-message-entry"
          >
            {showDate && (
              <div className="messaging-date-separator">
                <span>{getDayLabel(item.createdAt)}</span>
              </div>
            )}

            {kind === 'call'
              ? <CallHistoryEntry entry={item} userId={currentUserId} />
              : <MessageBubble message={item} currentUserId={currentUserId} recipientDisplayName={recipientDisplayName} />}

          </div>
        )
      })}
    </div>
  )
}