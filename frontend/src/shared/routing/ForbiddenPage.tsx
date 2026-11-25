import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

function ForbiddenPage() {
  const { t } = useTranslation()

  return (
    <main className="dashboard-main">
      <section className="dashboard-error" role="alert">
        <h1>{t('forbidden.title')}</h1>
        <p>{t('forbidden.message')}</p>
        <Link className="dashboard-retry" to="/dashboard">
          {t('forbidden.back')}
        </Link>
      </section>
    </main>
  )
}

export default ForbiddenPage