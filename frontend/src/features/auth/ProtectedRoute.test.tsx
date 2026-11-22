import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import {
  CurrentProfileContext,
  type ProfileState,
} from './currentProfile'
import ProtectedRoute from './ProtectedRoute'

vi.mock('@clerk/react', () => ({
  useUser: () => ({ isLoaded: true, user: { id: 'user_1' } }),
}))

function renderRoute(state: ProfileState, reload = vi.fn()) {
  render(
    <CurrentProfileContext.Provider value={{ state, reload }}>
      <MemoryRouter initialEntries={['/dashboard']}>
        <Routes>
          <Route
            path="/dashboard"
            element={
              <ProtectedRoute>
                <p>dashboard</p>
              </ProtectedRoute>
            }
          />
          <Route path="/pending-access" element={<p>pending</p>} />
        </Routes>
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )

  return reload
}

const baseProfile = {
  id: '1',
  email: 'jane@example.com',
  displayName: 'Jane Doe',
  isActive: true,
}

describe('ProtectedRoute', () => {
  it('redirects a user without role to /pending-access', () => {
    renderRoute({ status: 'ready', profile: { ...baseProfile, roles: [] } })

    expect(screen.getByText('pending')).toBeInTheDocument()
    expect(screen.queryByText('dashboard')).not.toBeInTheDocument()
  })

  it('lets an approved user reach the dashboard', () => {
    renderRoute({ status: 'ready', profile: { ...baseProfile, roles: ['Director'] } })

    expect(screen.getByText('dashboard')).toBeInTheDocument()
  })

  it('shows the retry state when synchronization failed', async () => {
    const reload = renderRoute({ status: 'failed', message: 'Conflit de compte.' })

    expect(screen.getByRole('alert')).toHaveTextContent('Conflit de compte.')
    await userEvent.click(screen.getByRole('button', { name: 'Réessayer' }))

    expect(reload).toHaveBeenCalledOnce()
  })
})
