import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import { CurrentProfileContext } from '../auth/currentProfile'
import UsersPage from './UsersPage'
import type { User } from './types'

const get = vi.fn()
const put = vi.fn()
const client = { get, put }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const profileState = {
  status: 'ready' as const,
  profile: {
    id: 'director-1',
    email: 'vega@example.com',
    displayName: 'Vega',
    isActive: true,
    roles: ['Director'],
  },
}

function renderUsers() {
  return render(
    <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/users']}>
        <UsersPage />
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

// The select offers the same labels as the badges: scope assertions to the cell.
function roleCell(label: string) {
  const cell = screen
    .getAllByText(label)
    .map((element) => element.closest('[data-label="Rôle"]'))
    .find((cell): cell is HTMLElement => cell !== null)

  expect(cell, `expected a role badge for ${label}`).toBeTruthy()
  return cell as HTMLElement
}

function user(overrides: Partial<User> = {}): User {
  return {
    id: 'user-1',
    email: 'tom@example.com',
    displayName: 'Tom',
    isActive: true,
    roles: ['MechanicPreparer'],
    ...overrides,
  }
}

describe('UsersPage', () => {
  beforeEach(() => {
    get.mockReset()
    put.mockReset()
  })

  it('lists every profile with its role label', async () => {
    get.mockResolvedValue([
      user(),
      user({ id: 'user-2', email: 'marie@example.com', displayName: 'Marie', roles: ['SalesAdvisor'] }),
    ])

    renderUsers()

    expect(await screen.findByText('tom@example.com')).toBeInTheDocument()
    expect(screen.getByText('marie@example.com')).toBeInTheDocument()
    expect(roleCell('Mécanicien / préparateur')).toBeInTheDocument()
    expect(roleCell('Conseiller aux ventes')).toBeInTheDocument()
  })

  it('flags a profile that has no role yet', async () => {
    get.mockResolvedValue([user({ id: 'pending-1', roles: [] })])

    renderUsers()

    expect(await screen.findByText('En attente d’accès')).toBeInTheDocument()
  })

  it('shows the empty state when nobody has signed up', async () => {
    get.mockResolvedValue([])

    renderUsers()

    expect(await screen.findByText('Aucun compte utilisateur')).toBeInTheDocument()
  })

  it('offers the three roles in a select for each profile', async () => {
    get.mockResolvedValue([user()])

    renderUsers()

    await screen.findByText('tom@example.com')

    const select = screen.getByLabelText('Rôle de Tom')
    expect(select).toHaveTextContent('Directeur ventes / F&A')
    expect(select).toHaveTextContent('Conseiller aux ventes')
    expect(select).toHaveTextContent('Mécanicien / préparateur')
  })

  it('assigns a role through the API and refetches the list', async () => {
    get.mockResolvedValueOnce([user()])
    put.mockResolvedValue(user({ roles: ['SalesAdvisor'] }))
    get.mockResolvedValueOnce([user({ roles: ['SalesAdvisor'] })])

    renderUsers()

    await screen.findByText('tom@example.com')

    await userEvent.selectOptions(screen.getByLabelText('Rôle de Tom'), 'SalesAdvisor')
    await userEvent.click(screen.getByRole('button', { name: 'Attribuer' }))

    await waitFor(() =>
      expect(put).toHaveBeenCalledWith('/users/user-1/role', {
        body: { roleName: 'SalesAdvisor' },
      }),
    )
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(roleCell('Conseiller aux ventes')).toBeInTheDocument()
  })

  it('keeps the current role visible when the API refuses the assignment', async () => {
    get.mockResolvedValue([user()])
    put.mockRejectedValue(new ApiError(409, 'At least one Director must remain.'))

    renderUsers()

    await screen.findByText('tom@example.com')

    await userEvent.selectOptions(screen.getByLabelText('Rôle de Tom'), 'Director')
    await userEvent.click(screen.getByRole('button', { name: 'Attribuer' }))

    expect(await screen.findByText('At least one Director must remain.')).toBeInTheDocument()
    expect(roleCell('Mécanicien / préparateur')).toBeInTheDocument()
  })

  it('shows the error state and retries on demand', async () => {
    get.mockRejectedValue(new ApiError(403, 'Aucun de vos rôles ne permet cette action.'))

    renderUsers()

    const retry = await screen.findByRole('button', { name: 'Réessayer' })
    expect(screen.getByText('Aucun de vos rôles ne permet cette action.')).toBeInTheDocument()

    get.mockResolvedValue([user()])
    await userEvent.click(retry)

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(await screen.findByText('tom@example.com')).toBeInTheDocument()
  })
})
