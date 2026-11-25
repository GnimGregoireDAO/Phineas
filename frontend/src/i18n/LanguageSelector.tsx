import { useTranslation } from 'react-i18next'
import { currentLanguage, SUPPORTED_LANGUAGES } from './index'
import './languages.css'

interface LanguageSelectorProps {
  className?: string
}

function LanguageSelector({ className = 'language-selector' }: LanguageSelectorProps) {
  const { t, i18n } = useTranslation()
  const active = currentLanguage()

  return (
    <div aria-label={t('language.label')} className={className} role="group">
      {SUPPORTED_LANGUAGES.map((language) => (
        <button
          aria-pressed={language === active}
          key={language}
          lang={language}
          onClick={() => void i18n.changeLanguage(language)}
          title={t(`language.names.${language}`)}
          type="button"
        >
          {language.toUpperCase()}
        </button>
      ))}
    </div>
  )
}

export default LanguageSelector