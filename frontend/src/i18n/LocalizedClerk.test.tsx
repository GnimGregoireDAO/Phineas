import { render, screen } from '@testing-library/react'
import { act } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import i18n from './index'
import LocalizedClerk from './LocalizedClerk'

const providers: Array<{ key?: string; locale?: string }> = []

vi.mock('@clerk/react', () => ({
  ClerkProvider: ({ children, key, localization }: {
    children: React.ReactNode
    key?: string
    localization?: { locale?: string }
  }) => {
    providers.push({ key, locale: localization?.locale })
    return <div data-testid="clerk-provider">{children}</div>
  },
}))

vi.mock('../App', () => ({ default: () => <div>App</div> }))

describe('LocalizedClerk', () => {
  afterEach(async () => {
    providers.length = 0
    await i18n.changeLanguage('fr')
  })

  it('remounts the Clerk provider with the new localization when the language changes', async () => {
    render(<LocalizedClerk clerkKey="pk_test_local" />)

    expect(screen.getByTestId('clerk-provider')).toBeInTheDocument()
    expect(providers).toHaveLength(1)

    await act(async () => {
      await i18n.changeLanguage('es')
    })

    expect(providers).toHaveLength(2)
    expect(providers[1].locale).not.toBe(providers[0].locale)
    expect(providers[1].locale).toContain('es')
  })
})
