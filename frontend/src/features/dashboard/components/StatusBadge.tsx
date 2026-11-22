import type { ReactNode } from 'react'
import { statusLabels } from '../messages'
import type { VehicleStatus } from '../types'

// Each status keeps its own icon and label so it never relies on colour alone.
const icons: Record<VehicleStatus, ReactNode> = {
  InInspection: <path d="M14.7 6.3a4 4 0 0 0-5 5L4 17l3 3 5.7-5.7a4 4 0 0 0 5-5l-2.4 2.4-2.3-.7-.7-2.3z" />,
  Cleaning: <path d="M12 3s6 6.2 6 10.5a6 6 0 0 1-12 0C6 9.2 12 3 12 3z" />,
  Available: <path d="m5 12.5 4.5 4.5L19 7.5" />,
  Reserved: <path d="M7 4h10v16l-5-3.500L7 20z" />,
  Sold: <path d="M4 12h16M14 6l6 6-6 6" />,
}

export default function StatusBadge({ status }: { status: VehicleStatus }) {
  return (
    <span className={`status-badge status-badge-${status}`}>
      <svg
        aria-hidden="true"
        fill="none"
        height="14"
        stroke="currentColor"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="2"
        viewBox="0 0 24 24"
        width="14"
      >
        {icons[status]}
      </svg>
      {statusLabels[status]}
    </span>
  )
}
