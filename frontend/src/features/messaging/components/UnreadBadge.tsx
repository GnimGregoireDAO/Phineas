import { messagingMessages } from '../messages'

interface UnreadBadgeProps {
  count: number
}

export function UnreadBadge({ count }: UnreadBadgeProps) {
  if (count <= 0) {
    return null
  }

  return (
    <span
      className="messaging-unread-badge"
      aria-label={messagingMessages.unreadMessages(count)}
      title={messagingMessages.unreadMessages(count)}
    >
      {count > 99 ? '99+' : count}
    </span>
  )
}