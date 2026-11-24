import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import { CurrentProfileContext } from '../auth/currentProfile'
import VehicleListPage from './VehicleListPage'
import type { PagedResult, Vehicle } from './types'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const profileState = {
  status: 'ready' as const,
  profile: {
    id: 'u1',
    email: 'marie@example.com',
    displayName: 'Marie Tremblay',
    isActive: true,
    roles: ['Director'],
  },
}

function renderList(initialEntry = '/vehicles') {
  return render(
    <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
      <MemoryRouter initialEntries={[initialEntry]}>
        <VehicleListPage />
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

function vehicle(overrides: Partial<Vehicle> = {}): Vehicle {
  return {
    id: 'v1',
    make: 'Honda',
    model: 'Civic',
    year: 2020,
    mileage: 38450,
    vin: '2HGFE2F59NH512347',
    color: 'Gris météore',
    description: 'Un seul propriétaire.',
    status: 'Available',
    qrCode: 'STK-22418',
    ...overrides,
  }
}

function page(items: Vehicle[], totalCount = items.length): PagedResult<Vehicle> {
  return { items, page: 1, pageSize: 20, totalCount }
}

describe('VehicleListPage', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('renders the vehicles returned by the API', async () => {
    get.mockResolvedValue(page([vehicle(), vehicle({ id: 'v2', model: 'Corolla' })]))

    renderList()

    expect(await screen.findByText('2020 Honda Civic')).toBeInTheDocument()
    expect(screen.getByText('2020 Honda Corolla')).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: 'Ouvrir' })).toHaveLength(2)
  })

  it('shows the empty state when nothing matches', async () => {
    get.mockResolvedValue(page([]))

    renderList()

    expect(await screen.findByText('Aucun véhicule ne correspond')).toBeInTheDocument()
  })

  it('shows the error state and retries on demand', async () => {
    get.mockRejectedValue(new ApiError(500, 'Le service est indisponible.'))
    renderList()

    const retry = await screen.findByRole('button', { name: 'Réessayer' })
    expect(retry).toBeInTheDocument()

    get.mockResolvedValue(page([vehicle()]))
    await userEvent.click(retry)

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(await screen.findByText('2020 Honda Civic')).toBeInTheDocument()
  })

  it('passes the status filter from the URL to the API', async () => {
    get.mockResolvedValue(page([vehicle()]))

    renderList('/vehicles?status=Available')

    await screen.findByText('2020 Honda Civic')

    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        expect.stringContaining('status=Available'),
        expect.anything(),
      ),
    )
  })

  it('updates the search after the debounce window', async () => {
    get.mockResolvedValue(page([vehicle()]))
    renderList()

    expect(await screen.findByText('2020 Honda Civic')).toBeInTheDocument()

    vi.useFakeTimers()
    try {
      get.mockClear()

      fireEvent.change(screen.getByLabelText('Recherche'), {
        target: { value: 'Tesla' },
      })

      expect(get).not.toHaveBeenCalled()

      await vi.advanceTimersByTimeAsync(350)
    } finally {
      vi.useRealTimers()
    }

    await waitFor(() =>
      expect(get).toHaveBeenCalledWith(
        expect.stringContaining('search=Tesla'),
        expect.anything(),
      ),
    )
  })
})
