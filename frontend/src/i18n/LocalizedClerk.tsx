import { ClerkProvider } from '@clerk/react'
import { enUS, esES, frFR } from '@clerk/localizations'
import { useTranslation } from 'react-i18next'
import App from '../App'
import { currentLanguage } from './index'

const clerkLocalizations = { fr: frFR, en: enUS, es: esES }

function LocalizedClerk({ clerkKey }: { clerkKey: string }) {
  useTranslation()

  return (
    <ClerkProvider localization={clerkLocalizations[currentLanguage()]} publishableKey={clerkKey}>
      <App />
    </ClerkProvider>
  )
}

export default LocalizedClerk