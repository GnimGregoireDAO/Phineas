import { Link } from 'react-router-dom'
import { statusLabels } from '../messages'
import type { StatusCount } from '../types'

export default function StatusSummaryCards({ counts }: { counts: StatusCount[] }) {
  return (
    <ul className="status-cards">
      {counts.map(({ status, count }) => (
        <li key={status}>
          <Link className="status-card" to={`/vehicles?status=${status}`}>
            <span className="status-card-count">{count}</span>
            <span className="status-card-label">{statusLabels[status]}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
