import { Link } from 'react-router-dom'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import EmptyState from '../../shared/ui/EmptyState'
import { roleLabels } from '../../shared/roles'
import { useCurrentProfile } from '../auth/currentProfile'
import QuickActions from './components/QuickActions'
import RecentChangesList from './components/RecentChangesList'
import StatusSummaryCards from './components/StatusSummaryCards'
import { messages } from './messages'
import { useDashboard } from './useDashboard'

function DashboardPage() {
  const { state, hasRole } = useCurrentProfile()
  const dashboard = useDashboard()

  // ProtectedRoute guarantees a ready profile with at least one role.
  if (state.status !== 'ready') {
    return null
  }

  const { profile } = state
  const roleText = profile.roles.map((role) => roleLabels[role] ?? role).join(', ')

  return (
    <main className="dashboard-content">
      <section className="dashboard-welcome" aria-labelledby="dashboard-title">
        <span className="dashboard-date">{messages.workspace}</span>
        <h1 id="dashboard-title">{messages.greeting(profile.displayName)}</h1>
        <p>{roleText}</p>
      </section>

      <section aria-labelledby="actions-title">
        <h2 className="dashboard-section-title" id="actions-title">
          {messages.quickActionsTitle}
        </h2>
        <QuickActions />
      </section>

      {dashboard.status === 'loading' ? (
        <LoadingState message={messages.loading} />
      ) : null}

      {dashboard.status === 'error' ? (
        <ErrorState
          headingLevel="h2"
          message={dashboard.error.message}
          onRetry={dashboard.reload}
          title={messages.errorTitle}
        />
      ) : null}

      {dashboard.status === 'ready' && dashboard.data.totalVehicles === 0 ? (
        <EmptyState
          message={messages.emptyInventoryMessage}
          title={messages.emptyInventoryTitle}
        >
          {hasRole('Director', 'SalesAdvisor') ? (
            <Link className="quick-action" to="/vehicles/new">
              {messages.addVehicle}
            </Link>
          ) : null}
        </EmptyState>
      ) : null}

      {dashboard.status === 'ready' && dashboard.data.totalVehicles > 0 ? (
        <section aria-labelledby="summary-title">
          <h2 className="dashboard-section-title" id="summary-title">
            {messages.summaryTitle}
          </h2>
          <StatusSummaryCards counts={dashboard.data.vehiclesByStatus} />
        </section>
      ) : null}

      {dashboard.status === 'ready' ? (
        <section aria-labelledby="recent-title">
          <h2 className="dashboard-section-title" id="recent-title">
            {messages.recentTitle}
          </h2>
          <RecentChangesList changes={dashboard.data.recentStatusChanges} />
        </section>
      ) : null}
    </main>
  )
}

export default DashboardPage
