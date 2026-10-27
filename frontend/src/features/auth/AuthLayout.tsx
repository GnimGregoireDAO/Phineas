import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

interface AuthLayoutProps {
  children: ReactNode
}

function AuthLayout({ children }: AuthLayoutProps) {
  return (
    <div className="auth-page">
      <a className="skip-link" href="#auth-main">
        Aller au contenu
      </a>
      <aside className="auth-brand-panel" aria-label="Phineas">
        <Link className="auth-brand" to="/login" aria-label="Phineas, page de connexion">
          <span className="auth-brand-mark" aria-hidden="true">P</span>
          <span>
            <span className="auth-brand-name">Phineas</span>
            <span className="auth-brand-caption">Concession Rive-Nord</span>
          </span>
        </Link>

        <div className="auth-story">
          <span className="auth-kicker">Espace de travail</span>
          <h1>Chaque véhicule a sa clé. Chaque dossier, sa place.</h1>
          <ul className="auth-benefits">
            <li><span aria-hidden="true">↗</span> Un scan pour localiser un véhicule</li>
            <li><span aria-hidden="true">✓</span> Des statuts à jour en temps réel</li>
            <li><span aria-hidden="true">▣</span> Des documents financiers protégés</li>
          </ul>
        </div>

        <p className="auth-brand-footer">
          Application interne <span aria-hidden="true">·</span> Connexion chiffrée
          <span aria-hidden="true"> · </span> Conforme à la Loi 25
        </p>
      </aside>

      <main className="auth-main" id="auth-main">
        <header className="auth-topbar">
          <span className="auth-secure-label">
            <span className="secure-dot" aria-hidden="true" />
            Connexion sécurisée
          </span>
          <div className="auth-languages" aria-label="Langue actuelle : français">
            <span aria-current="true">FR</span>
            <span>EN</span>
            <span>ES</span>
          </div>
        </header>

        <section className="auth-card" aria-labelledby="auth-form-title">
          {children}
        </section>

        <footer className="auth-main-footer">
          Besoin d’aide? Contactez votre directeur ou le soutien technique au poste 204.
        </footer>
      </main>
    </div>
  )
}

export default AuthLayout
