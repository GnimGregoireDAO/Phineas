import EmptyState from '../../../shared/ui/EmptyState'
import { formatRelativeTime } from '../formatRelativeTime'
import { messages, statusLabels } from '../messages'
import type { RecentStatusChange } from '../types'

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
          <strong>{change.vehicleLabel}</strong>
          <span className="recent-change-statuses">
            {statusLabels[change.previousStatus]} → {statusLabels[change.newStatus]}
          </span>
          <span className="recent-change-meta">
            par {change.changedByName} ·{' '}
            <time dateTime={change.changedAt}>{formatRelativeTime(change.changedAt)}</time>
          </span>
        </li>
      ))}
    </ul>
  )
}
