import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import LanguageSelector from '../../i18n/LanguageSelector'

interface AuthLayoutProps {
  children: ReactNode
}

function AuthLayout({ children }: AuthLayoutProps) {
  const { t } = useTranslation()

  return (
    <div className="auth-page">
      <a className="skip-link" href="#auth-main">
        {t('skipToContent')}
      </a>
      <aside className="auth-brand-panel" aria-label="Phineas">
        <Link className="auth-brand" to="/login" aria-label={t('auth.brandHome')}>
          <span className="auth-brand-mark" aria-hidden="true">P</span>
          <span>
            <span className="auth-brand-name">Phineas</span>
            <span className="auth-brand-caption">{t('brandCaption')}</span>
          </span>
        </Link>

        <div className="auth-story">
          <span className="auth-kicker">{t('auth.workspace')}</span>
          <h1>{t('auth.headline')}</h1>
          <ul className="auth-benefits">
            <li><span aria-hidden="true">↗</span> {t('auth.benefitScan')}</li>
            <li><span aria-hidden="true">✓</span> {t('auth.benefitRealtime')}</li>
            <li><span aria-hidden="true">▣</span> {t('auth.benefitDocuments')}</li>
          </ul>
        </div>

        <p className="auth-brand-footer">
          {t('auth.footerInternal')} <span aria-hidden="true">·</span> {t('auth.footerEncrypted')}
          <span aria-hidden="true"> · </span>
          <Link className="auth-privacy-link" to="/privacy">{t('auth.footerPrivacy')}</Link>
        </p>
      </aside>

      <main className="auth-main" id="auth-main">
        <header className="auth-topbar">
          <span className="auth-secure-label">
            <span className="secure-dot" aria-hidden="true" />
            {t('auth.secure')}
          </span>
          <LanguageSelector className="auth-languages" />
        </header>

        <section className="auth-card" aria-labelledby="auth-form-title">
          {children}
        </section>

        <footer className="auth-main-footer">{t('auth.help')}</footer>
      </main>
    </div>
  )
}

export default AuthLayout