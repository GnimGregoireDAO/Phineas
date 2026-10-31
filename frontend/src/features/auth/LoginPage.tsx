import { Show, SignIn } from '@clerk/react'
import { Navigate, useSearchParams } from 'react-router-dom'
import AuthLayout from './AuthLayout'
import { clerkAppearance } from './clerkAppearance'

function LoginPage() {
  const [searchParams] = useSearchParams()
  const sessionExpired = searchParams.get('expired') === '1'

  return (
    <AuthLayout>
      <Show when="signed-out">
        <div className="auth-progress" aria-label="Étape 1 sur 2">
          <span className="auth-progress-step auth-progress-step-active">
            <span className="auth-step-number">1</span>
            Identifiants
          </span>
          <span className="auth-progress-rule" aria-hidden="true" />
          <span className="auth-progress-step">
            <span className="auth-step-number">2</span>
            Vérification
          </span>
        </div>
        <div className="auth-card-heading">
          <span className="auth-eyebrow">Espace membre</span>
          <h2 id="auth-form-title">Connexion</h2>
          <p>Utilisez le compte fourni par votre concession.</p>
        </div>
        {sessionExpired && (
          <p className="dashboard-error" role="alert">
            Votre session a expiré. Reconnectez-vous pour continuer.
          </p>
        )}
        <SignIn
          fallbackRedirectUrl="/dashboard"
          path="/login"
          routing="path"
          signUpUrl="/signup"
          appearance={clerkAppearance}
        />
        <p className="auth-support">
          Besoin d’aide? Contactez votre directeur ou le soutien technique au poste 204.
        </p>
      </Show>
      <Show when="signed-in">
        <Navigate to="/dashboard" replace />
      </Show>
    </AuthLayout>
  )
}

export default LoginPage
