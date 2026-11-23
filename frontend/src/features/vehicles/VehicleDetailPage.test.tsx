import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import VehicleDetailPage from './VehicleDetailPage'
import type { Vehicle } from './types'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

function renderDetail() {
  return render(
    <MemoryRouter initialEntries={['/vehicles/v1']}>
      <Routes>
        <Route element={<VehicleDetailPage />} path="/vehicles/:vehicleId" />
      </Routes>
    </MemoryRouter>,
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

describe('VehicleDetailPage', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('renders every vehicle field', async () => {
    get.mockResolvedValue(vehicle)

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
})
