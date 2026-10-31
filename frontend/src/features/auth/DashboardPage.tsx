import { useAuth, useUser, UserButton } from '@clerk/react'
import { useEffect, useState } from 'react'
import { Link, Navigate } from 'react-router-dom'

type SyncState =
  | { status: 'syncing' }
  | { status: 'failed'; message: string }
  | { status: 'ready'; profile: AppUserProfile }

interface AppUserProfile {
  id: string
  email: string
  displayName: string
  isActive: boolean
  roles: string[]
}

const apiBaseUrl = (
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5131/api/v1'
).replace(/\/+$/, '')

const roleLabels: Record<string, string> = {
  Director: 'Directeur ventes / F&A',
  SalesAdvisor: 'Conseiller aux ventes',
  MechanicPreparer: 'Mécanicien / préparateur',
}

type ClerkUser = NonNullable<ReturnType<typeof useUser>['user']>

function getAccountType(user: ClerkUser): string {
  const accountType: unknown = user.unsafeMetadata.accountType

  return typeof accountType === 'string' && accountType in roleLabels
    ? accountType
    : 'SalesAdvisor'
}

function isAppUserProfile(value: unknown): value is AppUserProfile {
  if (typeof value !== 'object' || value === null) {
    return false
  }

  const profile = value as Record<string, unknown>

  return typeof profile.id === 'string'
    && typeof profile.email === 'string'
    && typeof profile.displayName === 'string'
    && typeof profile.isActive === 'boolean'
    && Array.isArray(profile.roles)
    && profile.roles.every((role) => typeof role === 'string')
}

function DashboardPage() {
  const { getToken, signOut } = useAuth()
  const { isLoaded, user } = useUser()
  const [syncState, setSyncState] = useState<SyncState>({ status: 'syncing' })
  const accountType = user ? getAccountType(user) : 'SalesAdvisor'

  useEffect(() => {
    if (!isLoaded || !user) {
      return
    }

    const controller = new AbortController()

    async function synchronizeProfile() {
      setSyncState({ status: 'syncing' })

      try {
        const token = await getToken()
        if (!token) {
          throw new Error('La session Clerk ne fournit pas de jeton d’accès.')
        }

        const response = await fetch(`${apiBaseUrl}/auth/me`, {
          method: 'PUT',
          headers: {
            Authorization: `Bearer ${token}`,
            Accept: 'application/json',
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({ accountType }),
          signal: controller.signal,
        })

        if (response.status === 401) {
          await signOut({ redirectUrl: '/login?expired=1' })
          return
        }
        if (!response.ok) {
          throw new Error(
            `La synchronisation du profil a échoué (HTTP ${response.status}).`,
          )
        }

        const responseBody: unknown = await response.json()
        if (!isAppUserProfile(responseBody)) {
          throw new Error('L’API a retourné un profil utilisateur invalide.')
        }

        setSyncState({ status: 'ready', profile: responseBody })
      } catch (error) {
        if (controller.signal.aborted) {
          return
        }

        const message = error instanceof Error
          ? error.message
          : 'Une erreur inattendue est survenue.'
        console.error('Impossible de synchroniser le profil Clerk avec l’API.', error)
        setSyncState({ status: 'failed', message })
      }
    }

    void synchronizeProfile()

    return () => controller.abort()
  }, [accountType, getToken, isLoaded, signOut, user])

  if (isLoaded && !user) {
    return <Navigate to="/login" replace />
  }

  if (!isLoaded || !user) {
    return (
      <main className="dashboard-loading" role="status" aria-live="polite">
        Chargement de votre session…
      </main>
    )
  }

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
          {syncState.status === 'ready' && (
            <span className="dashboard-role">
              {syncState.profile.roles.map((role) => roleLabels[role] ?? role).join(', ')}
            </span>
          )}
          <UserButton />
        </div>
      </header>

      <main className="dashboard-main">
        {syncState.status === 'syncing' && (
          <p className="dashboard-status" role="status" aria-live="polite">
            Chargement de votre profil…
          </p>
        )}
        {syncState.status === 'failed' && (
          <section className="dashboard-error" role="alert">
            <h1>Impossible de charger votre espace</h1>
            <p>{syncState.message}</p>
            <p>Vérifiez que l’API Phineas est démarrée et réessayez.</p>
          </section>
        )}
        {syncState.status === 'ready' && (
          <section className="dashboard-welcome" aria-labelledby="dashboard-title">
            <span className="dashboard-date">ESPACE DE TRAVAIL</span>
            <h1 id="dashboard-title">Bonjour {syncState.profile.displayName}</h1>
            <p>Bienvenue dans votre espace Phineas.</p>
            <div className="dashboard-profile-card">
              <span className="dashboard-profile-mark" aria-hidden="true">
                {syncState.profile.displayName.slice(0, 1).toLocaleUpperCase('fr-CA')}
              </span>
              <div>
                <span className="dashboard-profile-label">Votre type de compte</span>
                <strong>
                  {syncState.profile.roles
                    .map((role) => roleLabels[role] ?? role)
                    .join(', ') || 'Aucun rôle attribué'}
                </strong>
              </div>
            </div>
          </section>
        )}
      </main>
    </div>
  )
}

export default DashboardPage
