import { currentLanguage } from '../../../i18n'
import { messagingMessages } from '../messages'
import type { Message } from '../types'

interface MessageBubbleProps {
  message: Message
  currentUserId: string
  recipientDisplayName: string
}

export function MessageBubble({
  message,
  currentUserId,
  recipientDisplayName,
}: MessageBubbleProps) {
  const isOwnMessage =
    message.senderId === currentUserId

  const formattedTime = new Intl.DateTimeFormat(
    currentLanguage(),
    {
      hour: '2-digit',
      minute: '2-digit',
    },
  ).format(new Date(message.createdAt))

  const senderName = isOwnMessage
    ? messagingMessages.you
    : recipientDisplayName

  return (
    <div
      className={[
        'messaging-message-row',
        isOwnMessage ? 'is-own' : 'is-received',
      ].join(' ')}
    >
      <article
        className="messaging-message-bubble"
        aria-label={senderName}
      >
        <p className="messaging-message-content">
          {message.content}
        </p>

        <time
          className="messaging-message-time"
          dateTime={message.createdAt}
        >
          {formattedTime}
        </time>
      </article>
    </div>
  )
}