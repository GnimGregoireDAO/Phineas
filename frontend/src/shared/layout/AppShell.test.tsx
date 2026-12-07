import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { CurrentProfileContext } from '../../features/auth/currentProfile'
import { MessagingContext } from '../../features/messaging/messagingContext'
import type { User } from '../../features/users/types'
import AppShell from './AppShell'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

vi.mock('@clerk/react', () => ({
  UserButton: () => <div>user-button</div>,
}))

function user(overrides: Partial<User> = {}): User {
  return {
    id: 'u1',
    email: 'a@example.com',
    displayName: 'A',
    isActive: true,
    roles: ['SalesAdvisor'],
    ...overrides,
  }
}

function renderShell(
  roles: string[],
  unreadCount = 0,
) {
  const state = {
    status: 'ready' as const,
    profile: {
      id: 'me',
      email: 'vega@example.com',
      displayName: 'Vega',
      isActive: true,
      roles,
    },
  }

  return render(
    <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/dashboard']}>
        <MessagingContext.Provider
          value={{
            connectionState: 'connected',
            unreadCount,
            revision: 0,
            messageRevision: 0,
            reconnect: vi.fn(),
            refresh: vi.fn(),
          }}
        >
          <AppShell />
        </MessagingContext.Provider>
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

describe('AppShell', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('shows the users link to a Director', () => {
    get.mockResolvedValue([user()])

    renderShell(['Director'])

    expect(screen.getByRole('link', { name: /Utilisateurs/ })).toBeInTheDocument()
  })

  it('hides the users link from a non-Director', () => {
    renderShell(['SalesAdvisor'])

    expect(screen.queryByRole('link', { name: /Utilisateurs/ })).not.toBeInTheDocument()
  })

  it('counts profiles that await a role', async () => {
    get.mockResolvedValue([
      user({ id: 'pending-1', roles: [] }),
      user({ id: 'pending-2', roles: [] }),
      user({ id: 'approved', roles: ['SalesAdvisor'] }),
    ])

    renderShell(['Director'])

    const link = screen.getByRole('link', { name: /Utilisateurs/ })
    expect(await screen.findByText('2')).toHaveClass('app-nav-badge')
    expect(link).toContainElement(screen.getByText('2'))
  })

  it('omits the badge when every profile has a role', async () => {
    get.mockResolvedValue([user(), user({ id: 'u2' })])

    renderShell(['Director'])

    await screen.findByRole('link', { name: /Utilisateurs/ })
    expect(document.querySelector('.app-nav-badge')).toBeNull()
  })

  it('keeps the sidebar usable when the count request fails', async () => {
    get.mockRejectedValue(new Error('network down'))

    renderShell(['Director'])

    expect(await screen.findByRole('link', { name: /Utilisateurs/ })).toBeInTheDocument()
    expect(document.querySelector('.app-nav-badge')).toBeNull()
  })

  it.each([
    'Director',
    'SalesAdvisor',
    'MechanicPreparer',
  ])(
    'shows the messaging link to a %s',
    (role) => {
      get.mockResolvedValue([])

      renderShell([role])

      expect(
        screen.getByRole('link', {
          name: /Messagerie/,
        }),
      ).toHaveAttribute('href', '/messaging')
    },
  )

  it('shows the unread messaging badge', () => {
    renderShell(['SalesAdvisor'], 5)

    const link = screen.getByRole('link', {
      name: /Messagerie/,
    })

    expect(link).toContainElement(
      screen.getByText('5'),
    )
  })

  it('hides the messaging badge when there are no unread messages', () => {
    renderShell(['SalesAdvisor'], 0)

    expect(
      document.querySelector(
        '.messaging-unread-badge',
      ),
    ).toBeNull()
  })

  it('caps the displayed unread count at 99+', () => {
    renderShell(['SalesAdvisor'], 150)

    expect(
      screen.getByText('99+'),
    ).toBeInTheDocument()
  })
})
