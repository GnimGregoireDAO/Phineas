import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'

function SignupPage() {
  const [notice, setNotice] = useState('')

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setNotice(
      'La création de compte n’est pas encore configurée. Demandez une invitation à un directeur.',
    )
  }

  return (
    <div className="auth-page">
      <aside className="auth-intro">
        <Link className="auth-brand" to="/login" aria-label="Phineas, accueil">
          <span className="auth-brand-mark" aria-hidden="true">
            P
          </span>
          <span className="auth-brand-name">Phineas</span>
        </Link>

        <div className="auth-story">
          <span className="auth-kicker">Bienvenue dans l’équipe</span>
          <h1>Un espace de travail pensé pour votre équipe.</h1>
          <p>
            Créez votre compte pour rejoindre l’espace interne de votre
            concession.
          </p>
        </div>

        <span className="auth-legal">Phineas · Espace interne</span>
      </aside>

      <main className="auth-main">
        <section className="auth-card" aria-labelledby="signup-title">
          <div className="auth-card-heading">
            <h2 id="signup-title">Créer un compte</h2>
            <p>Remplissez vos informations pour commencer.</p>
          </div>

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="form-field">
              <label htmlFor="signup-name">Nom complet</label>
              <input
                autoComplete="name"
                id="signup-name"
                name="name"
                placeholder="Votre nom"
                required
                type="text"
              />
            </div>

            <div className="form-field">
              <label htmlFor="signup-email">Adresse courriel</label>
              <input
                autoComplete="email"
                id="signup-email"
                name="email"
                placeholder="nom@concession.ca"
                required
                type="email"
              />
            </div>

            <div className="form-field">
              <label htmlFor="signup-password">Mot de passe</label>
              <input
                autoComplete="new-password"
                id="signup-password"
                minLength={8}
                name="password"
                placeholder="8 caractères minimum"
                required
                type="password"
              />
            </div>

            <button className="auth-submit" type="submit">
              Créer mon compte
            </button>
          </form>

          {notice && (
            <p className="auth-notice" role="status">
              {notice}
            </p>
          )}

          <p className="auth-invitation-note">
            Les comptes du personnel sont créés sur invitation d’un directeur.
            L’inscription publique n’est pas activée.
          </p>

          <p className="auth-switch">
            Vous avez déjà un compte?{' '}
            <Link className="auth-link" to="/login">
              Se connecter
            </Link>
          </p>
        </section>
      </main>
    </div>
  )
}

export default SignupPage
