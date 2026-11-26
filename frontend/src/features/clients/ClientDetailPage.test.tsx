import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import { CurrentProfileContext } from '../auth/currentProfile'
import ClientDetailPage from './ClientDetailPage'
import type { Client } from './types'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const profileState = {
  status: 'ready' as const,
  profile: {
    id: 'u1',
    email: 'staff@example.com',
    displayName: 'Staff Test',
    isActive: true,
    roles: ['SalesAdvisor'],
  },
}

const alpha: Client = {
  id: 'c1',
  name: 'Client Alpha',
  email: 'alpha@example.com',
  phone: null,
  address: '1 rue Exemple',
}

const emptyDocuments = { items: [], page: 1, pageSize: 50, totalCount: 0 }

function respondWith(value: Client) {
  return (path: string) => Promise.resolve(path.startsWith('/documents') ? emptyDocuments : value)
}

function renderDetail() {
  return render(
    <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/clients/c1']}>
        <Routes>
          <Route path="/clients/:clientId" element={<ClientDetailPage />} />
        </Routes>
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

describe('ClientDetailPage', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('renders the client profile and its documents panel', async () => {
    get.mockImplementation(respondWith(alpha))

    renderDetail()

    expect(await screen.findByRole('heading', { name: 'Client Alpha' })).toBeInTheDocument()
    expect(screen.getByText('alpha@example.com')).toBeInTheDocument()
    expect(screen.getByText('1 rue Exemple')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Modifier' })).toHaveAttribute('href', '/clients/c1/edit')
    expect(await screen.findByRole('heading', { name: 'Documents' })).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith(expect.stringContaining('/documents?clientId=c1'), expect.anything())
  })

  it('shows the not-found state on 404', async () => {
    get.mockRejectedValue(new ApiError(404, 'The requested client does not exist.'))

    renderDetail()

    expect(await screen.findByText('Client introuvable')).toBeInTheDocument()
  })
})