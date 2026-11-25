import { SignOutButton, useUser } from '@clerk/react'
import { useTranslation } from 'react-i18next'
import { Navigate } from 'react-router-dom'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import { useCurrentProfile } from './currentProfile'

function PendingAccessPage() {
  const { t } = useTranslation()
  const { isLoaded, user } = useUser()
  const { state, reload } = useCurrentProfile()

  if (isLoaded && !user) {
    return <Navigate to="/login" replace />
  }

  if (!isLoaded || state.status === 'syncing') {
    return <LoadingState message={t('sessionLoading')} />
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
        <span className="dashboard-date">{t('pending.kicker')}</span>
        <h1 id="pending-title">{t('pending.hello', { name: state.profile.displayName })}</h1>
        <p>{t('pending.message', { email: state.profile.email })}</p>
        <div className="pending-actions">
          <button className="dashboard-retry" onClick={reload} type="button">
            {t('pending.retry')}
          </button>
          <SignOutButton redirectUrl="/login">
            <button className="dashboard-retry" type="button">
              {t('pending.signOut')}
            </button>
          </SignOutButton>
        </div>
      </section>
    </main>
  )
}

export default PendingAccessPage