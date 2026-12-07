import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import {
  MemoryRouter,
  Route,
  RouterProvider,
  Routes,
  createMemoryRouter,
} from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import { CurrentProfileContext } from '../auth/currentProfile'
import VehicleDetailPage from './VehicleDetailPage'
import type { Vehicle } from './types'

const get = vi.fn()
const post = vi.fn()
const put = vi.fn()
const del = vi.fn()
const client = { get, post, put, del }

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

function renderDetail() {
  return render(
    <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/vehicles/v1']}>
        <Routes>
          <Route element={<VehicleDetailPage />} path="/vehicles/:vehicleId" />
        </Routes>
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

const vehicle: Vehicle = {
  id: 'v1',
  make: 'Honda',
  model: 'Civic EX',
  year: 2022,
  mileage: 38450,
  vin: '2HGFE2F59NH512347',
  color: 'Gris météore',
  description: 'Caméra de recul, Apple CarPlay.',
  status: 'InInspection',
  qrCode: 'STK-22418',
}

const emptyDocuments = { items: [], page: 1, pageSize: 50, totalCount: 0 }
const emptyAnnouncements = {
  items: [],
  page: 1,
  pageSize: 20,
  totalCount: 0,
}

function respondWith(value: Vehicle) {
  return (path: string) =>  {
    if (path.startsWith('/documents')) {
      return Promise.resolve(emptyDocuments)
    }

    if (path.startsWith('/announcements')) {
      return Promise.resolve(emptyAnnouncements)
    }

    return Promise.resolve(value)
  }
}

describe('VehicleDetailPage', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('renders every vehicle field', async () => {
    get.mockImplementation(respondWith(vehicle))

    renderDetail()

    expect(await screen.findByRole('heading', { name: 'Honda Civic EX' })).toBeInTheDocument()
    expect(screen.getByText('2HGFE2F59NH512347')).toBeInTheDocument()
    expect(screen.getByText('STK-22418')).toBeInTheDocument()
    expect(screen.getByText('Gris météore')).toBeInTheDocument()
    expect(screen.getByText('Caméra de recul, Apple CarPlay.')).toBeInTheDocument()
  })

  it('shows an explicit not-found state on 404', async () => {
    get.mockRejectedValue(new ApiError(404, 'Introuvable.'))

    renderDetail()

    expect(await screen.findByText('Véhicule introuvable')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Retour à l’inventaire' })).toHaveAttribute(
      'href',
      '/vehicles',
    )
  })

  it('confirms then deletes the vehicle and returns to the inventory', async () => {
    get.mockImplementation(respondWith(vehicle))
    del.mockResolvedValue(undefined)

    const router = createMemoryRouter(
      [
        { path: '/vehicles/:vehicleId', element: <VehicleDetailPage /> },
        { path: '/vehicles', element: <p>Inventaire</p> },
      ],
      { initialEntries: ['/vehicles/v1'] },
    )

    render(
      <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
        <RouterProvider router={router} />
      </CurrentProfileContext.Provider>,
    )

    // fireEvent keeps the dialog interaction deterministic across environments;
    // user-event's pointer handling is not what this test is about.
    fireEvent.click(await screen.findByRole('button', { name: 'Supprimer' }))

    const title = await screen.findByRole('heading', { name: 'Supprimer le véhicule' })
    const dialog = title.closest('dialog') as HTMLElement

    expect(dialog).toHaveTextContent('Voulez-vous vraiment supprimer')

    fireEvent.click(within(dialog).getByRole('button', { name: 'Supprimer' }))

    await waitFor(() => expect(del).toHaveBeenCalledWith('/vehicles/v1', expect.anything()))
    await waitFor(() => expect(router.state.location.pathname).toBe('/vehicles'))
    expect(screen.getByText('Inventaire')).toBeInTheDocument()
  })

  it('keeps the vehicle visible when deletion is refused', async () => {
    const user = userEvent.setup()
    get.mockImplementation(respondWith(vehicle))
    del.mockRejectedValue(new ApiError(409, 'Ce véhicule a des données liées.'))

    const router = createMemoryRouter(
      [{ path: '/vehicles/:vehicleId', element: <VehicleDetailPage /> }],
      { initialEntries: ['/vehicles/v1'] },
    )

    render(
      <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
        <RouterProvider router={router} />
      </CurrentProfileContext.Provider>,
    )

    await user.click(await screen.findByRole('button', { name: 'Supprimer' }))
    const title = await screen.findByRole('heading', { name: 'Supprimer le véhicule' })
    const dialog = title.closest('dialog') as HTMLElement

    await user.click(within(dialog).getByRole('button', { name: 'Supprimer' }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'Ce véhicule a des données liées.',
    )
    expect(router.state.location.pathname).toBe('/vehicles/v1')
  })
})
