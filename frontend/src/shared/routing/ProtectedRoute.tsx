import i18n from '../../i18n'
import { useUser } from '@clerk/react'
import { Navigate, Outlet } from 'react-router-dom'
import { useCurrentProfile } from '../../features/auth/currentProfile'
import type { RoleName } from '../roles'
import ErrorState from '../ui/ErrorState'
import LoadingState from '../ui/LoadingState'
import ForbiddenPage from './ForbiddenPage'

interface ProtectedRouteProps {
  roles?: RoleName[]
}

// Layout route: renders the nested routes only for an approved, authorized user.
// This is UX only; the API enforces the real authorization.
function ProtectedRoute({ roles }: ProtectedRouteProps) {
  const { isLoaded, user } = useUser()
  const { state, reload, hasRole } = useCurrentProfile()

  if (isLoaded && !user) {
    return <Navigate to="/login" replace />
  }

  if (!isLoaded || state.status === 'syncing') {
    return <LoadingState message={i18n.t('sessionLoading')} />
  }

  if (state.status === 'failed') {
    return (
      <main className="dashboard-main">
        <ErrorState message={state.message} onRetry={reload} />
      </main>
    )
  }

  if (state.profile.roles.length === 0) {
    return <Navigate to="/pending-access" replace />
  }

  if (roles && !hasRole(...roles)) {
    return <ForbiddenPage />
  }

  return <Outlet />
}

export default ProtectedRoute
