import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'
import { resources } from './resources'

export const SUPPORTED_LANGUAGES = ['fr', 'en', 'es'] as const
export type AppLanguage = (typeof SUPPORTED_LANGUAGES)[number]
export const LANGUAGE_STORAGE_KEY = 'phineas.language'

const locales: Record<AppLanguage, string> = {
  fr: 'fr-CA',
  en: 'en-CA',
  es: 'es-MX',
}

export function toAppLanguage(value: string | null | undefined): AppLanguage {
  const short = (value ?? '').slice(0, 2).toLowerCase()

  return (SUPPORTED_LANGUAGES as readonly string[]).includes(short) ? (short as AppLanguage) : 'fr'
}

export function currentLanguage(): AppLanguage {
  return toAppLanguage(i18n.resolvedLanguage ?? i18n.language)
}

export function currentLocale(): string {
  return locales[currentLanguage()]
}

export function localized<T extends object>(catalogs: Record<AppLanguage, T>): T {
  const active = () => catalogs[currentLanguage()]

  return new Proxy({} as T, {
    get: (_target, key) => Reflect.get(active(), key),
    has: (_target, key) => Reflect.has(active(), key),
    ownKeys: () => Reflect.ownKeys(active()),
    getOwnPropertyDescriptor: (_target, key) => {
      const descriptor = Reflect.getOwnPropertyDescriptor(active(), key)

      return descriptor ? { ...descriptor, configurable: true } : undefined
    },
  })
}

function syncDocumentLanguage() {
  if (typeof document !== 'undefined') {
    document.documentElement.lang = currentLanguage()
  }
}

i18n.on('languageChanged', syncDocumentLanguage)

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'fr',
    supportedLngs: [...SUPPORTED_LANGUAGES],
    load: 'languageOnly',
    initAsync: false,
    interpolation: { escapeValue: false },
    detection: {
      order: ['localStorage', 'navigator'],
      lookupLocalStorage: LANGUAGE_STORAGE_KEY,
      caches: ['localStorage'],
    },
  })

syncDocumentLanguage()

export default i18n