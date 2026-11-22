import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ReactNode } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import {
  CurrentProfileContext,
  type ProfileState,
} from './currentProfile'
import PendingAccessPage from './PendingAccessPage'

vi.mock('@clerk/react', () => ({
  useUser: () => ({ isLoaded: true, user: { id: 'user_1' } }),
  SignOutButton: ({ children }: { children: ReactNode }) => children,
}))

function renderPage(state: ProfileState, reload = vi.fn()) {
  render(
    <CurrentProfileContext.Provider value={{ state, reload }}>
      <MemoryRouter initialEntries={['/pending-access']}>
        <Routes>
          <Route path="/pending-access" element={<PendingAccessPage />} />
          <Route path="/dashboard" element={<p>dashboard</p>} />
        </Routes>
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )

  return reload
}

const pendingProfile: ProfileState = {
  status: 'ready',
  profile: {
    id: '1',
    email: 'jane@example.com',
    displayName: 'Jane Doe',
    isActive: true,
    roles: [],
  },
}

describe('PendingAccessPage', () => {
  it('renders the name and reloads on click', async () => {
    const reload = renderPage(pendingProfile)

    expect(screen.getByText(/Jane Doe/)).toBeInTheDocument()
    expect(screen.getByText(/jane@example.com/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Vérifier à nouveau' }))

    expect(reload).toHaveBeenCalledOnce()
  })

  it('redirects to the dashboard once a role is assigned', () => {
    renderPage({
      status: 'ready',
      profile: {
        id: '1',
        email: 'jane@example.com',
        displayName: 'Jane Doe',
        isActive: true,
        roles: ['SalesAdvisor'],
      },
    })

    expect(screen.getByText('dashboard')).toBeInTheDocument()
  })
})
