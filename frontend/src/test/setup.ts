import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, beforeEach } from 'vitest'
import i18n from '../i18n'

await i18n.changeLanguage('fr')

beforeEach(async () => {
  if (i18n.resolvedLanguage !== 'fr') {
    await i18n.changeLanguage('fr')
  }
})

afterEach(cleanup)