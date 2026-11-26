import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import {
  RouterProvider,
  createMemoryRouter,
  useParams,
} from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import type { Vehicle } from './types'
import VehicleEditPage from './VehicleEditPage'

const get = vi.fn()
const post = vi.fn()
const put = vi.fn()
const del = vi.fn()
const client = { get, post, put, del }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

function LocationProbe() {
  const { vehicleId } = useParams()
  return <p>Fiche {vehicleId}</p>
}

function createRouter() {
  return createMemoryRouter(
    [
      { path: '/vehicles/:vehicleId/edit', element: <VehicleEditPage /> },
      { path: '/vehicles/:vehicleId', element: <LocationProbe /> },
    ],
    { initialEntries: ['/vehicles/v1/edit'] },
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
  description: 'Un seul propriétaire.',
  status: 'InInspection',
  qrCode: 'STK-22418',
}

describe('VehicleEditPage', () => {
  it('loads the vehicle, submits changes and returns to the detail page', async () => {
    const user = userEvent.setup()
    get.mockResolvedValue(vehicle)
    put.mockResolvedValue(vehicle)
    const router = createRouter()

    render(<RouterProvider router={router} />)

    expect(await screen.findByRole('heading', { name: 'Modifier Honda Civic EX' }))
      .toBeInTheDocument()
    expect(screen.getByLabelText('Marque')).toHaveValue('Honda')

    await user.clear(screen.getByLabelText('Kilométrage'))
    await user.type(screen.getByLabelText('Kilométrage'), '40000')
    await user.click(screen.getByRole('button', { name: 'Enregistrer les modifications' }))

    expect(await screen.findByText('Fiche v1')).toBeInTheDocument()
    expect(put).toHaveBeenCalledWith(
      '/vehicles/v1',
      expect.objectContaining({
        body: expect.objectContaining({ mileage: 40000, vin: '2HGFE2F59NH512347' }),
      }),
    )
  })

  it('shows an explicit state when the vehicle does not exist', async () => {
    get.mockRejectedValue(new ApiError(404, 'Introuvable.'))
    const router = createRouter()

    render(<RouterProvider router={router} />)

    expect(await screen.findByText('Véhicule introuvable')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/vehicles/v1/edit')
  })
})
