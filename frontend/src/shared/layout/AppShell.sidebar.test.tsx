import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { CurrentProfileContext, type ProfileState } from '../../features/auth/currentProfile'
import AppShell, { SIDEBAR_COLLAPSED_KEY } from './AppShell'

const client = { get: vi.fn().mockResolvedValue([]) }

vi.mock('@clerk/react', () => ({
  UserButton: () => null,
}))

vi.mock('../../features/messaging/messagingContext', () => ({
  useMessaging: () => ({ unreadCount: 0 }),
}))

vi.mock('../../features/calling/callingContext', () => ({
  useCalling: () => ({ missedCount: 0 }),
}))

vi.mock('../api/useApiClient', () => ({
  useApiClient: () => client,
}))

const hideLabel = /Masquer le menu|Hide the menu/
const showLabel = /Afficher le menu|Show the menu/
const closeLabel = /Fermer le menu|Close the menu/

function renderShell() {
  const state: ProfileState = {
    status: 'ready',
    profile: { id: 'u1', email: 'staff@example.com', displayName: 'Staff Test', isActive: true, roles: ['SalesAdvisor'] },
  }

  const view = render(
    <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/dashboard']}>
        <AppShell />
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )

  return view.container.querySelector('.app-shell') as HTMLElement
}

describe('AppShell sidebar', () => {
  beforeEach(() => {
    window.localStorage.clear()
  })

  it('hides the desktop menu and brings it back, remembering the choice', async () => {
    const user = userEvent.setup()
    const shell = renderShell()

    await user.click(screen.getByRole('button', { name: hideLabel }))

    expect(shell).toHaveClass('app-shell-collapsed')
    expect(window.localStorage.getItem(SIDEBAR_COLLAPSED_KEY)).toBe('1')

    await user.click(screen.getByRole('button', { name: /^Menu$/ }))

    expect(shell).not.toHaveClass('app-shell-collapsed')
    expect(window.localStorage.getItem(SIDEBAR_COLLAPSED_KEY)).toBe('0')
  })

  it('starts collapsed when the menu was hidden before', () => {
    window.localStorage.setItem(SIDEBAR_COLLAPSED_KEY, '1')

    expect(renderShell()).toHaveClass('app-shell-collapsed')
  })

  it('toggles the desktop menu with Ctrl + B', () => {
    const shell = renderShell()

    fireEvent.keyDown(window, { key: 'b', ctrlKey: true })
    expect(shell).toHaveClass('app-shell-collapsed')

    fireEvent.keyDown(window, { key: 'B', ctrlKey: true })
    expect(shell).not.toHaveClass('app-shell-collapsed')
  })

  it('opens the mobile menu from the side bar and closes it from outside, a link or Escape', async () => {
    const user = userEvent.setup()
    const shell = renderShell()
    const open = () => user.click(screen.getByRole('button', { name: showLabel }))

    await open()
    expect(shell).toHaveClass('app-shell-drawer-open')
    await user.click(screen.getByRole('button', { name: closeLabel }))
    expect(shell).not.toHaveClass('app-shell-drawer-open')

    await open()
    await user.click(screen.getByRole('link', { name: /Clients/ }))
    expect(shell).not.toHaveClass('app-shell-drawer-open')

    await open()
    fireEvent.keyDown(window, { key: 'Escape' })
    expect(shell).not.toHaveClass('app-shell-drawer-open')
  })
})