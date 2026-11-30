import { ClerkProvider } from '@clerk/react'
import { enUS, esES, frFR } from '@clerk/localizations'
import { useTranslation } from 'react-i18next'
import App from '../App'
import { currentLanguage } from './index'

const clerkLocalizations = { fr: frFR, en: enUS, es: esES }

function LocalizedClerk({ clerkKey }: { clerkKey: string }) {
  // Subscribe to i18n.language so the provider is remounted with the new
  // localization when the user switches language.
  const { i18n } = useTranslation()
  const language = currentLanguage()

  return (
    <ClerkProvider
      key={`${clerkKey}-${i18n.language}`}
      localization={clerkLocalizations[language]}
      publishableKey={clerkKey}
    >
      <App />
    </ClerkProvider>
  )
}

export default LocalizedClerk
