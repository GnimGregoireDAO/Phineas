import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import { clientMessages } from '../features/clients/messages'
import { formatMoney } from '../features/transactions/format'
import ErrorState from '../shared/ui/ErrorState'
import i18n, { currentLocale, localized } from './index'
import LanguageSelector from './LanguageSelector'

describe('i18n', () => {
  afterEach(async () => {
    await i18n.changeLanguage('fr')
  })

  it('switches shared texts, feature catalogs and formats when the user picks a language', async () => {
    const user = userEvent.setup()
    render(
      <>
        <LanguageSelector />
        <ErrorState message="x" onRetry={() => undefined} />
      </>,
    )

    expect(screen.getByRole('button', { name: 'Réessayer' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'FR' })).toHaveAttribute('aria-pressed', 'true')

    await user.click(screen.getByRole('button', { name: 'EN' }))

    expect(await screen.findByRole('button', { name: 'Retry' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'EN' })).toHaveAttribute('aria-pressed', 'true')
    expect(clientMessages.searchPlaceholder).toBe('Name or email')
    expect(currentLocale()).toBe('en-CA')
    expect(document.documentElement.lang).toBe('en')
    expect(formatMoney(25000)).toContain('25,000.00')

    await user.click(screen.getByRole('button', { name: 'ES' }))

    expect(await screen.findByRole('button', { name: 'Reintentar' })).toBeInTheDocument()
    expect(clientMessages.searchPlaceholder).toBe('Nombre o correo')
  })

  it('falls back to French for an unsupported language', async () => {
    await i18n.changeLanguage('de')

    expect(clientMessages.searchPlaceholder).toBe('Nom ou courriel')
  })

  it('exposes the keys of the active catalog', () => {
    const catalog = localized({ fr: { a: 'un' }, en: { a: 'one' }, es: { a: 'uno' } })

    expect(Object.keys(catalog)).toEqual(['a'])
    expect(catalog.a).toBe('un')
  })
})