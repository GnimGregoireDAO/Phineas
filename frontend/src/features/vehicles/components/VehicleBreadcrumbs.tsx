import i18n from '../../../i18n'
import { Link } from 'react-router-dom'
import { messages } from '../messages'

interface TrailItem {
  label: string
  to?: string
}

// Breadcrumb shown at the top of every inventory screen.
function VehicleBreadcrumbs({ trail }: { trail: TrailItem[] }) {
  return (
    <nav aria-label={i18n.t('breadcrumb')} className="breadcrumb">
      <Link to="/dashboard">{messages.breadcrumbHome}</Link>
      {trail.map((item) => (
        <span key={item.label}>
          <span aria-hidden="true">›</span>
          {item.to ? <Link to={item.to}>{item.label}</Link> : <span aria-current="page">{item.label}</span>}
        </span>
      ))}
    </nav>
  )
}

export default VehicleBreadcrumbs
