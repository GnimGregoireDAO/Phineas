import { Link } from 'react-router-dom'
import LanguageSelector from '../../i18n/LanguageSelector'
import { privacyMessages } from './privacyMessages'
import './privacy.css'

export default function PrivacyPage() {
  return (
    <main className="privacy-page">
      <header className="privacy-topbar">
        <Link className="privacy-brand" to="/login">
          <span aria-hidden="true" className="auth-brand-mark">P</span>
          <span>Phineas</span>
        </Link>
        <LanguageSelector />
      </header>

      <article className="privacy-content">
        <Link className="privacy-back" to="/login">← {privacyMessages.back}</Link>
        <h1>{privacyMessages.title}</h1>
        <p className="privacy-lead">{privacyMessages.lead}</p>

        <aside aria-labelledby="privacy-status-title" className="privacy-notice">
          <h2 id="privacy-status-title">{privacyMessages.statusTitle}</h2>
          <p>{privacyMessages.statusBody}</p>
        </aside>

        {privacyMessages.sections.map((section) => (
          <section className="privacy-section" key={section.title}>
            <h2>{section.title}</h2>
            {section.paragraphs.map((paragraph) => <p key={paragraph}>{paragraph}</p>)}
          </section>
        ))}

        <section className="privacy-contact">
          <h2>{privacyMessages.contactTitle}</h2>
          <p>{privacyMessages.contactPending}</p>
        </section>

        <p className="privacy-authority">
          {privacyMessages.authority}{' '}
          <a
            href="https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees"
            rel="noreferrer"
            target="_blank"
          >
            cai.gouv.qc.ca
          </a>
        </p>
      </article>
    </main>
  )
}
