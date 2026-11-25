import { Show, SignUp } from '@clerk/react'
import { useTranslation } from 'react-i18next'
import { Navigate } from 'react-router-dom'
import AuthLayout from './AuthLayout'
import { clerkAppearance } from './clerkAppearance'

function SignupPage() {
  const { t } = useTranslation()

  return (
    <AuthLayout>
      <Show when="signed-out">
        <div className="auth-progress" aria-label={t('auth.step')}>
          <span className="auth-progress-step auth-progress-step-active">
            <span className="auth-step-number">1</span>
            {t('auth.signup.account')}
          </span>
          <span className="auth-progress-rule" aria-hidden="true" />
          <span className="auth-progress-step">
            <span className="auth-step-number">2</span>
            {t('auth.verification')}
          </span>
        </div>
        <div className="auth-card-heading">
          <span className="auth-eyebrow">{t('auth.signup.eyebrow')}</span>
          <h2 id="auth-form-title">{t('auth.signup.title')}</h2>
          <p>{t('auth.signup.intro')}</p>
        </div>
        <SignUp
          fallbackRedirectUrl="/dashboard"
          path="/signup"
          routing="path"
          signInUrl="/login"
          appearance={clerkAppearance}
        />
      </Show>
      <Show when="signed-in">
        <Navigate to="/dashboard" replace />
      </Show>
    </AuthLayout>
  )
}

export default SignupPage