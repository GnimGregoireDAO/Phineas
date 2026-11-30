import { Link } from 'react-router-dom'
import { messages, statusLabels } from '../messages'
import type { StatusCount } from '../types'
import StatusBadge from './StatusBadge'

export default function StatusSummaryCards({ counts }: { counts: StatusCount[] }) {
  return (
    <ul className="status-cards">
      {counts.map(({ status, count }) => (
        <li key={status}>
          <Link
            aria-label={`${statusLabels[status]} : ${count}`}
            className="status-card"
            to={`/vehicles?status=${status}`}
          >
            <StatusBadge status={status} />
            <span aria-hidden="true" className="status-card-figure">
              <span className="status-card-count">{count}</span>
              <span className="status-card-unit">{messages.vehicleUnit(count)}</span>
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
