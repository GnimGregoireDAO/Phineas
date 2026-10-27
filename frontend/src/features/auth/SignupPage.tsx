import { Show, SignUp } from '@clerk/react'
import { useState } from 'react'
import { Navigate } from 'react-router-dom'
import AuthLayout from './AuthLayout'
import { clerkAppearance } from './clerkAppearance'

const accountTypes = [
  { value: 'Director', label: 'Directeur ventes / F&A' },
  { value: 'SalesAdvisor', label: 'Conseiller aux ventes' },
  { value: 'MechanicPreparer', label: 'Mécanicien / préparateur' },
] as const

function SignupPage() {
  const [accountType, setAccountType] = useState<string>(accountTypes[1].value)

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
          <p>Choisissez votre type de compte et vos identifiants.</p>
        </div>
        <div className="account-type-field">
          <label htmlFor="account-type">Type de compte</label>
          <select
            autoComplete="off"
            id="account-type"
            name="accountType"
            onChange={(event) => setAccountType(event.target.value)}
            value={accountType}
          >
            {accountTypes.map((type) => (
              <option key={type.value} value={type.value}>
                {type.label}
              </option>
            ))}
          </select>
        </div>
        <SignUp
          fallbackRedirectUrl="/dashboard"
          path="/signup"
          routing="path"
          signInUrl="/login"
          unsafeMetadata={{ accountType }}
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
