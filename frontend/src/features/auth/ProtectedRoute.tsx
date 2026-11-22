import { useUser } from '@clerk/react'
import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useCurrentProfile } from './currentProfile'
import ErrorState from './ErrorState'

function ProtectedRoute({ children }: { children: ReactNode }) {
  const { isLoaded, user } = useUser()
  const { state, reload } = useCurrentProfile()

  if (isLoaded && !user) {
    return <Navigate to="/login" replace />
  }

  if (!isLoaded || state.status === 'syncing') {
    return (
      <main className="dashboard-loading" role="status" aria-live="polite">
        Chargement de votre session…
      </main>
    )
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

  return children
}

export default ProtectedRoute
