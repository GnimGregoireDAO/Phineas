import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'

function LoginPage() {
  const [notice, setNotice] = useState('')

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setNotice(
      'La connexion n’est pas encore configurée. Aucune information n’a été envoyée.',
    )
  }

  return (
    <div className="auth-page">
      <aside className="auth-intro">
        <Link className="auth-brand" to="/login" aria-label="Phineas, connexion">
          <span className="auth-brand-mark" aria-hidden="true">
            P
          </span>
          <span className="auth-brand-name">Phineas</span>
        </Link>

        <div className="auth-story">
          <span className="auth-kicker">Espace de travail</span>
          <h1>Les opérations de votre concession, au même endroit.</h1>
          <p>
            Connectez-vous à votre espace interne pour retrouver vos outils de
            travail.
          </p>
        </div>

        <span className="auth-legal">Phineas · Espace interne</span>
      </aside>

      <main className="auth-main">
        <section className="auth-card" aria-labelledby="login-title">
          <div className="auth-card-heading">
            <h2 id="login-title">Bon retour</h2>
            <p>Entrez vos identifiants pour accéder à votre compte.</p>
          </div>

          <form className="auth-form" onSubmit={handleSubmit}>
            <div className="form-field">
              <label htmlFor="login-email">Adresse courriel</label>
              <input
                autoComplete="username"
                id="login-email"
                name="email"
                placeholder="nom@concession.ca"
                required
                type="email"
              />
            </div>

            <div className="form-field">
              <label htmlFor="login-password">Mot de passe</label>
              <input
                autoComplete="current-password"
                id="login-password"
                name="password"
                placeholder="Entrez votre mot de passe"
                required
                type="password"
              />
            </div>

            <div className="auth-form-options">
              <label className="checkbox-label" htmlFor="remember-me">
                <input id="remember-me" name="remember-me" type="checkbox" />
                Se souvenir de moi
              </label>
              <span className="auth-link" aria-disabled="true">
                Mot de passe oublié?
              </span>
            </div>

            <button className="auth-submit" type="submit">
              Se connecter
            </button>
          </form>

          {notice && (
            <p className="auth-notice" role="status">
              {notice}
            </p>
          )}

          <p className="auth-switch">
            Vous n’avez pas de compte?{' '}
            <Link className="auth-link" to="/signup">
              Créer un compte
            </Link>
          </p>
        </section>
      </main>
    </div>
  )
}

export default LoginPage
