import { SignOutButton, useUser } from '@clerk/react'
import { Navigate } from 'react-router-dom'
import { useCurrentProfile } from './currentProfile'
import ErrorState from './ErrorState'

function PendingAccessPage() {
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

  if (state.profile.roles.length > 0) {
    return <Navigate to="/dashboard" replace />
  }

  return (
    <main className="dashboard-main">
      <section className="dashboard-welcome" aria-labelledby="pending-title">
        <span className="dashboard-date">ACCÈS EN ATTENTE</span>
        <h1 id="pending-title">Bonjour {state.profile.displayName}</h1>
        <p>
          Votre compte ({state.profile.email}) est créé, mais aucun rôle ne
          vous a encore été attribué. Un directeur doit activer votre accès.
        </p>
        <div className="pending-actions">
          <button className="dashboard-retry" onClick={reload} type="button">
            Vérifier à nouveau
          </button>
          <SignOutButton redirectUrl="/login">
            <button className="dashboard-retry" type="button">
              Se déconnecter
            </button>
          </SignOutButton>
        </div>
      </section>
    </main>
  )
}

export default PendingAccessPage
