import i18n from '../../../i18n'
import { Link } from 'react-router-dom'
import { clientMessages } from '../messages'

interface TrailItem {
    label: string
    to?: string
}

function ClientBreadcrumbs({ trail }: { trail: TrailItem[] }) {
    return (
        <nav aria-label={i18n.t('breadcrumb')} className="breadcrumb">
            <Link to="/dashboard">{clientMessages.breadcrumbHome}</Link>
            {trail.map((item) => (
                <span key={item.label}>
          <span aria-hidden="true">›</span>
                    {item.to ? <Link to={item.to}>{item.label}</Link> : <span aria-current="page">{item.label}</span>}
        </span>
            ))}
        </nav>
    )
}

export default ClientBreadcrumbs