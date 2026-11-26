import { useCallback, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import EmptyState from '../../shared/ui/EmptyState'
import { roleLabels } from '../../shared/roles'
import { useCurrentProfile } from '../auth/currentProfile'
import ConnectionBanner from './components/ConnectionBanner'
import QuickActions from './components/QuickActions'
import RecentChangesList from './components/RecentChangesList'
import StatusSummaryCards from './components/StatusSummaryCards'
import { messages } from './messages'
import { useDashboard } from './useDashboard'
import { useVehicleStatusHub } from './useVehicleStatusHub'

// Several vehicles can change status in the same second: one refetch is enough.
const MinimumRefetchIntervalMs = 1000

const dateFormat = new Intl.DateTimeFormat('fr-CA', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
})

function capitalize(text: string) {
  return text.charAt(0).toUpperCase() + text.slice(1)
}

function DashboardPage() {
  const { state, hasRole } = useCurrentProfile()
  const dashboard = useDashboard()
  const [today] = useState(() => new Date())

  const lastRefetchAt = useRef(0)
  const { reload } = dashboard
  const refetch = useCallback(() => {
    const now = Date.now()

    if (now - lastRefetchAt.current < MinimumRefetchIntervalMs) {
      return
    }

    lastRefetchAt.current = now
    reload()
  }, [reload])

  const connectionState = useVehicleStatusHub({
    onReconnected: refetch,
    onStatusChanged: refetch,
  })

  // ProtectedRoute guarantees a ready profile with at least one role.
  if (state.status !== 'ready') {
    return null
  }

  const { profile } = state
  const roleText = profile.roles.map((role) => roleLabels[role] ?? role).join(', ')
  const tracked =
    dashboard.status === 'ready'
      ? ` · ${dashboard.data.totalVehicles} véhicule${dashboard.data.totalVehicles > 1 ? 's' : ''} suivi${dashboard.data.totalVehicles > 1 ? 's' : ''}`
      : ''

  return (
    <div className="dashboard-content">
      <header className="dashboard-heading">
        <div>
          <p className="dashboard-date">
            {capitalize(dateFormat.format(today))}
            {tracked}
          </p>
          <h1 id="dashboard-title">{messages.greeting(profile.displayName)}</h1>
          <p className="dashboard-role-line">{roleText}</p>
        </div>
        <QuickActions />
      </header>

      {connectionState === 'reconnecting' || connectionState === 'disconnected' ? (
        <ConnectionBanner
          onRetry={() => {
            // Manual reload is explicit: bypass the throttle.
            lastRefetchAt.current = 0
            reload()
          }}
          state={connectionState}
        />
      ) : null}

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
            <Link className="quick-action quick-action-primary" to="/vehicles/new">
              {messages.addVehicle}
            </Link>
          ) : null}
        </EmptyState>
      ) : null}

      {dashboard.status === 'ready' && dashboard.data.totalVehicles > 0 ? (
        <section aria-labelledby="summary-title">
          <h2 className="visually-hidden" id="summary-title">
            {messages.summaryTitle}
          </h2>
          <StatusSummaryCards counts={dashboard.data.vehiclesByStatus} />
        </section>
      ) : null}

      {dashboard.status === 'ready' ? (
        <section className="panel" aria-labelledby="recent-title">
          <div className="panel-heading">
            <h2 className="dashboard-section-title" id="recent-title">
              {messages.recentTitle}
            </h2>
            <span className="panel-caption">{messages.recentCaption}</span>
          </div>
          <RecentChangesList changes={dashboard.data.recentStatusChanges} />
        </section>
      ) : null}
    </div>
  )
}

export default DashboardPage
