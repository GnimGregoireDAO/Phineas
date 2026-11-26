import { Link } from 'react-router-dom'

function ForbiddenPage() {
  return (
    <main className="dashboard-main">
      <section className="dashboard-error" role="alert">
        <h1>Accès refusé</h1>
        <p>Votre rôle ne vous permet pas d’accéder à cette page.</p>
        <Link className="dashboard-retry" to="/dashboard">
          Retour au tableau de bord
        </Link>
      </section>
    </main>
  )
}

export default ForbiddenPage
