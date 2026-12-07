import { currentLanguage } from '../../../i18n'
import { messagingMessages } from '../messages'
import type { Conversation } from '../types'
import { UnreadBadge } from './UnreadBadge'

interface ConversationItemProps {
  conversation: Conversation
  currentUserId: string
  isSelected: boolean
  onSelect: (conversationId: string) => void
}

function getInitials(displayName: string): string {
  return displayName
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part.charAt(0).toUpperCase())
    .join('')
}

export function ConversationItem({
  conversation,
  currentUserId,
  isSelected,
  onSelect,
}: ConversationItemProps) {
  const { lastMessage } = conversation

  const preview = lastMessage
    ? lastMessage.senderId === currentUserId
      ? `${messagingMessages.you}: ${lastMessage.content}`
      : lastMessage.content
    : messagingMessages.noMessages

  const formattedTime = lastMessage
    ? new Intl.DateTimeFormat(currentLanguage(), {
        hour: '2-digit',
        minute: '2-digit',
      }).format(new Date(lastMessage.createdAt))
    : null

  const className = [
    'messaging-conversation-item',
    isSelected ? 'is-selected' : '',
    conversation.unreadCount > 0 ? 'has-unread' : '',
  ].filter(Boolean).join(' ')

  return (
    <button
      type="button"
      className={className}
      aria-pressed={isSelected}
      onClick={() => onSelect(conversation.id)}
    >
      <span
        className="messaging-avatar"
        aria-hidden="true"
      >
        {getInitials(conversation.recipientDisplayName)}
      </span>

      <span className="messaging-conversation-details">
        <span className="messaging-conversation-name">
          {conversation.recipientDisplayName}
        </span>

        <span className="messaging-conversation-preview">
          {preview}
        </span>
      </span>

      <span className="messaging-conversation-meta">
        {formattedTime && lastMessage && (
          <time dateTime={lastMessage.createdAt}>
            {formattedTime}
          </time>
        )}

        <UnreadBadge count={conversation.unreadCount} />
      </span>
    </button>
  )
}