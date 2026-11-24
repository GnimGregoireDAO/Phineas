import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import type { Vehicle } from '../types'
import QrLabelPage from './QrLabelPage'

const get = vi.fn()
const client = { get }

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

vi.mock('qrcode.react', () => ({
  QRCodeSVG: ({ value }: { value: string }) => (
    <div data-testid="qr-code" data-value={value} />
  ),
}))

function renderLabel(vehicleId = 'v1') {
  return render(
    <MemoryRouter initialEntries={[`/vehicles/${vehicleId}/qr`]}>
      <Routes>
        <Route element={<QrLabelPage />} path="/vehicles/:vehicleId/qr" />
      </Routes>
    </MemoryRouter>,
  )
}

function vehicle(overrides: Partial<Vehicle> = {}): Vehicle {
  return {
    id: 'v1',
    make: 'Honda',
    model: 'Civic',
    year: 2024,
    mileage: 12500,
    vin: 'HGCD5F7K0MR123456',
    color: 'Noir',
    description: 'Un seul propriétaire.',
    status: 'Available',
    qrCode: 'PHINEAS-SEED-VEHICLE-001',
    ...overrides,
  }
}

describe('QrLabelPage', () => {
  beforeEach(() => {
    get.mockReset()
  })

  it('renders the QR code of the loaded vehicle with a print action', async () => {
    get.mockResolvedValue(vehicle())

    renderLabel()

    const code = await screen.findByTestId('qr-code')
    expect(code).toHaveAttribute('data-value', 'PHINEAS-SEED-VEHICLE-001')
    expect(screen.getByText('2024 Honda Civic', { selector: '.qr-label-caption' })).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Imprimer l’étiquette' }),
    ).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/vehicles/v1', expect.anything())
  })

  it('prints the label when the print button is activated', async () => {
    get.mockResolvedValue(vehicle())
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined)

    renderLabel()
    await screen.findByTestId('qr-code')

    await userEvent.click(screen.getByRole('button', { name: 'Imprimer l’étiquette' }))

    expect(print).toHaveBeenCalledTimes(1)
  })

  it('does not display the VIN on the printed label', async () => {
    get.mockResolvedValue(vehicle())

    renderLabel()
    await screen.findByTestId('qr-code')

    expect(screen.queryByText('HGCD5F7K0MR123456')).not.toBeInTheDocument()
  })

  it('explains an unknown vehicle instead of rendering a code', async () => {
    get.mockRejectedValue(new ApiError(404, 'Le véhicule n’existe pas.'))

    renderLabel()

    expect(await screen.findByText('Véhicule introuvable')).toBeInTheDocument()
    expect(screen.queryByTestId('qr-code')).not.toBeInTheDocument()
  })

  it('surfaces a failed lookup with a retry', async () => {
    get.mockRejectedValue(new Error('network down'))

    renderLabel()

    expect(
      await screen.findByRole('button', { name: 'Réessayer' }),
    ).toBeInTheDocument()
  })
})
