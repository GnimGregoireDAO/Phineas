import EmptyState from '../../../shared/ui/EmptyState'
import { formatRelativeTime } from '../formatRelativeTime'
import { messages } from '../messages'
import type { RecentStatusChange } from '../types'
import StatusBadge from './StatusBadge'

function initials(name: string) {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join('')
}

export default function RecentChangesList({ changes }: { changes: RecentStatusChange[] }) {
  if (changes.length === 0) {
    return (
      <EmptyState
        title={messages.emptyRecentTitle}
        message={messages.emptyRecentMessage}
      />
    )
  }

  return (
    <ul className="recent-changes">
      {changes.map((change) => (
        <li
          className="recent-change"
          key={`${change.vehicleId}-${change.changedAt}`}
        >
          <span aria-hidden="true" className="recent-change-avatar">
            {initials(change.changedByName)}
          </span>
          <div className="recent-change-body">
            <p className="recent-change-text">
              <strong>{change.changedByName}</strong> {messages.changed}{' '}
              <strong>{change.vehicleLabel}</strong>
            </p>
            <p className="recent-change-statuses">
              <StatusBadge status={change.previousStatus} />
              <span aria-label={messages.to}>→</span>
              <StatusBadge status={change.newStatus} />
              <time dateTime={change.changedAt}>{formatRelativeTime(change.changedAt)}</time>
            </p>
          </div>
        </li>
      ))}
    </ul>
  )
}
