import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import {
  RouterProvider,
  createMemoryRouter,
  useParams,
} from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import VehicleCreatePage from './VehicleCreatePage'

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
      { path: '/vehicles/new', element: <VehicleCreatePage /> },
      { path: '/vehicles/:vehicleId', element: <LocationProbe /> },
    ],
    { initialEntries: ['/vehicles/new'] },
  )
}

async function fillValid(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('Marque'), 'Honda')
  await user.type(screen.getByLabelText('Modèle'), 'Civic')
  await user.type(screen.getByLabelText('Année'), '2022')
  await user.type(screen.getByLabelText('Kilométrage'), '38450')
}

describe('VehicleCreatePage', () => {
  it('creates the vehicle then opens its detail page', async () => {
    const user = userEvent.setup()
    post.mockResolvedValue({ id: 'v9', make: 'Honda', model: 'Civic' })
    const router = createRouter()

    render(<RouterProvider router={router} />)
    await fillValid(user)
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByText('Fiche v9')).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith(
      '/vehicles',
      expect.objectContaining({
        body: expect.objectContaining({ make: 'Honda', model: 'Civic', year: 2022 }),
      }),
    )
  })

  it('maps a server field error onto the matching input', async () => {
    const user = userEvent.setup()
    post.mockRejectedValue(
      new ApiError(409, 'Conflict.', { errors: { vin: ['A vehicle with this VIN already exists.'] } }),
    )
    const router = createRouter()

    render(<RouterProvider router={router} />)
    await fillValid(user)
    await user.type(screen.getByLabelText('VIN'), 'HGCD5F7K0MR123456')
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByText('Ce NIV existe déjà.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/vehicles/new')
  })

  it('shows a banner when the failure is not field-specific', async () => {
    const user = userEvent.setup()
    post.mockRejectedValue(new ApiError(500, 'Le service est indisponible.'))
    const router = createRouter()

    render(<RouterProvider router={router} />)
    await fillValid(user)
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Le service est indisponible.')
    expect(router.state.location.pathname).toBe('/vehicles/new')
    expect(screen.getByLabelText('Marque')).toHaveValue('Honda')
  })
})
