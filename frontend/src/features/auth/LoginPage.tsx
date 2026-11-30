import { Show, SignIn } from '@clerk/react'
import { useTranslation } from 'react-i18next'
import { Navigate, useSearchParams } from 'react-router-dom'
import AuthLayout from './AuthLayout'
import { clerkAppearance } from './clerkAppearance'

function LoginPage() {
  const { t } = useTranslation()
  const [searchParams] = useSearchParams()
  const sessionExpired = searchParams.get('expired') === '1'

  return (
    <AuthLayout>
      <Show when="signed-out">
        <div className="auth-progress" aria-label={t('auth.step')}>
          <span className="auth-progress-step auth-progress-step-active">
            <span className="auth-step-number">1</span>
            {t('auth.login.credentials')}
          </span>
          <span className="auth-progress-rule" aria-hidden="true" />
          <span className="auth-progress-step">
            <span className="auth-step-number">2</span>
            {t('auth.verification')}
          </span>
        </div>
        <div className="auth-card-heading">
          <span className="auth-eyebrow">{t('auth.login.eyebrow')}</span>
          <h2 id="auth-form-title">{t('auth.login.title')}</h2>
          <p>{t('auth.login.intro')}</p>
        </div>
        {sessionExpired && (
          <p className="dashboard-error" role="alert">
            {t('auth.login.expired')}
          </p>
        )}
        <SignIn
          fallbackRedirectUrl="/dashboard"
          path="/login"
          routing="path"
          signUpUrl="/signup"
          appearance={clerkAppearance}
        />
        <p className="auth-support">{t('auth.help')}</p>
      </Show>
      <Show when="signed-in">
        <Navigate to="/dashboard" replace />
      </Show>
    </AuthLayout>
  )
}

export default LoginPage