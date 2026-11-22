import { Link } from 'react-router-dom'
import type { RoleName } from '../../../shared/roles'
import { useCurrentProfile } from '../../auth/currentProfile'
import { messages } from '../messages'

interface QuickAction {
  label: string
  to: string
  roles: RoleName[]
  primary?: boolean
}

// Hiding an action is UX only: the API enforces who may create vehicles.
const quickActions: QuickAction[] = [
  { label: messages.scanQr, to: '/scan', roles: ['Director', 'SalesAdvisor', 'MechanicPreparer'] },
  { label: messages.addVehicle, to: '/vehicles/new', roles: ['Director', 'SalesAdvisor'], primary: true },
]

export default function QuickActions() {
  const { hasRole } = useCurrentProfile()

  return (
    <div className="quick-actions">
      {quickActions
        .filter((action) => hasRole(...action.roles))
        .map((action) => (
          <Link
            className={action.primary ? 'quick-action quick-action-primary' : 'quick-action'}
            key={action.to}
            to={action.to}
          >
            {action.label}
          </Link>
        ))}
    </div>
  )
}
