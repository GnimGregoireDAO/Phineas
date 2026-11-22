import { Show, SignUp } from '@clerk/react'
import { Navigate } from 'react-router-dom'
import AuthLayout from './AuthLayout'
import { clerkAppearance } from './clerkAppearance'

function SignupPage() {
  return (
    <AuthLayout>
      <Show when="signed-out">
        <div className="auth-progress" aria-label="Étape 1 sur 2">
          <span className="auth-progress-step auth-progress-step-active">
            <span className="auth-step-number">1</span>
            Votre compte
          </span>
          <span className="auth-progress-rule" aria-hidden="true" />
          <span className="auth-progress-step">
            <span className="auth-step-number">2</span>
            Vérification
          </span>
        </div>
        <div className="auth-card-heading">
          <span className="auth-eyebrow">Rejoindre l’équipe</span>
          <h2 id="auth-form-title">Créer un compte</h2>
          <p>Créez vos identifiants. Un administrateur activera votre accès.</p>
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
