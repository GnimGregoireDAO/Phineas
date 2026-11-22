import { UserButton } from '@clerk/react'
import { Link } from 'react-router-dom'
import { roleLabels } from '../../shared/roles'
import { useCurrentProfile } from './currentProfile'

function DashboardPage() {
  const { state } = useCurrentProfile()

  // ProtectedRoute guarantees a ready profile with at least one role.
  if (state.status !== 'ready') {
    return null
  }

  const { profile } = state

  return (
    <div className="dashboard-page">
      <header className="dashboard-header">
        <Link className="auth-brand dashboard-brand" to="/dashboard">
          <span className="auth-brand-mark" aria-hidden="true">P</span>
          <span>
            <span className="auth-brand-name">Phineas</span>
            <span className="auth-brand-caption">Concession Rive-Nord</span>
          </span>
        </Link>
        <div className="dashboard-account">
          <span className="dashboard-role">
            {profile.roles.map((role) => roleLabels[role] ?? role).join(', ')}
          </span>
          <UserButton />
        </div>
      </header>

      <main className="dashboard-main">
        <section className="dashboard-welcome" aria-labelledby="dashboard-title">
          <span className="dashboard-date">ESPACE DE TRAVAIL</span>
          <h1 id="dashboard-title">Bonjour {profile.displayName}</h1>
          <p>Bienvenue dans votre espace Phineas.</p>
          <div className="dashboard-profile-card">
            <span className="dashboard-profile-mark" aria-hidden="true">
              {profile.displayName.slice(0, 1).toLocaleUpperCase('fr-CA')}
            </span>
            <div>
              <span className="dashboard-profile-label">Votre type de compte</span>
              <strong>
                {profile.roles.map((role) => roleLabels[role] ?? role).join(', ')}
              </strong>
            </div>
          </div>
        </section>
      </main>
    </div>
  )
}

export default DashboardPage
