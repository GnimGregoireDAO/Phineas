import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import { CurrentProfileContext } from '../../auth/currentProfile'
import type { Vehicle } from '../types'
import QrScanPage from './QrScanPage'

const get = vi.fn()
const post = vi.fn()
const client = { get, post }

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

// The camera is replaced by explicit triggers so permission, success and denial
// paths are all exercisable without a real device.
vi.mock('./QrScanner', () => ({
  default: ({
    onScan,
    onError,
  }: {
    onScan: (code: string) => void
    onError: (error: { kind: string; message: string }) => void
  }) => (
    <div>
      <button onClick={() => onScan('PHINEAS-SEED-VEHICLE-001')} type="button">
        simulate-scan
      </button>
      <button
        onClick={() =>
          onError({ kind: 'permission-denied', message: 'denied' })
        }
        type="button"
      >
        simulate-camera-error
      </button>
    </div>
  ),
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

function renderScan() {
  return render(
    <CurrentProfileContext.Provider value={{ state: profileState, reload: vi.fn() }}>
      <MemoryRouter initialEntries={['/scan']}>
        <QrScanPage />
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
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

describe('QrScanPage', () => {
  beforeEach(() => {
    get.mockReset()
    post.mockReset()
    // jsdom has no secure context: the camera would stay disabled otherwise.
    Object.defineProperty(window, 'isSecureContext', {
      configurable: true,
      value: true,
    })
  })

  it('resolves the scanned code through the API and shows the vehicle', async () => {
    get.mockResolvedValue(vehicle())

    renderScan()

    await userEvent.click(screen.getByRole('button', { name: 'Activer la caméra' }))
    await userEvent.click(screen.getByRole('button', { name: 'simulate-scan' }))

    expect(await screen.findByText('2024 Honda Civic')).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith(
      '/vehicles/by-qr/PHINEAS-SEED-VEHICLE-001',
      expect.anything(),
    )
  })

  it('looks up a manually typed code', async () => {
    get.mockResolvedValue(vehicle())

    renderScan()

    await userEvent.type(screen.getByLabelText('Code du véhicule'), 'STK-22418')
    await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))

    expect(await screen.findByText('Véhicule trouvé')).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/vehicles/by-qr/STK-22418', expect.anything())
  })

  it('keeps the manual form usable when the camera is denied', async () => {
    renderScan()

    await userEvent.click(screen.getByRole('button', { name: 'Activer la caméra' }))
    await userEvent.click(screen.getByRole('button', { name: 'simulate-camera-error' }))

    expect(screen.getByText('Caméra indisponible')).toBeInTheDocument()
    expect(screen.getByLabelText('Code du véhicule')).toBeInTheDocument()
    // The manual lookup stays reachable, and the camera can be tried again.
    expect(screen.getByRole('button', { name: 'Activer la caméra' })).toBeEnabled()
    expect(screen.getByRole('button', { name: 'Rechercher' })).toBeInTheDocument()
  })

  it('shows a retry state for an unknown code', async () => {
    get.mockRejectedValue(new ApiError(404, 'Aucun véhicule ne correspond.'))

    renderScan()

    await userEvent.type(screen.getByLabelText('Code du véhicule'), 'UNKNOWN')
    await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))

    expect(await screen.findByText('Code inconnu')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Réessayer' })).toBeInTheDocument()
    expect(screen.queryByText('Véhicule trouvé')).not.toBeInTheDocument()
  })

  it('never renders vehicle data when the API refuses the request', async () => {
    get.mockRejectedValue(new ApiError(403, 'Aucun de vos rôles ne peut lire ce véhicule.'))

    renderScan()

    await userEvent.type(screen.getByLabelText('Code du véhicule'), 'STK-22418')
    await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))

    expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
    expect(
      screen.queryByText('Aucun de vos rôles ne peut lire ce véhicule.'),
    ).toBeInTheDocument()
    expect(screen.queryByText('2024 Honda Civic')).not.toBeInTheDocument()
  })

  it('changes the status of the scanned vehicle', async () => {
    get.mockResolvedValue(vehicle())
    post.mockResolvedValue(vehicle({ status: 'Reserved' }))

    renderScan()

    await userEvent.type(screen.getByLabelText('Code du véhicule'), 'STK-22418')
    await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))
    await screen.findByText('Véhicule trouvé')

    await userEvent.selectOptions(screen.getByLabelText('Statut'), 'Reserved')
    await userEvent.click(screen.getByRole('button', { name: 'Mettre à jour' }))

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith('/vehicles/v1/status', {
        body: { status: 'Reserved', note: undefined },
      }),
    )
    expect(await screen.findByText('Statut mis à jour.')).toBeInTheDocument()
    expect(screen.getAllByText('Réservé').length).toBeGreaterThan(0)
  })

  it('shows the API rejection without hiding the vehicle', async () => {
    get.mockResolvedValue(vehicle())
    post.mockRejectedValue(
      new ApiError(409, 'A vehicle cannot move between these two statuses.'),
    )

    renderScan()

    await userEvent.type(screen.getByLabelText('Code du véhicule'), 'STK-22418')
    await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))
    await screen.findByText('Véhicule trouvé')

    await userEvent.selectOptions(screen.getByLabelText('Statut'), 'Reserved')
    await userEvent.click(screen.getByRole('button', { name: 'Mettre à jour' }))

    expect(
      await screen.findByText('A vehicle cannot move between these two statuses.'),
    ).toBeInTheDocument()
    expect(screen.getByText('2024 Honda Civic')).toBeInTheDocument()
  })

  it('offers only preparation statuses to a mechanic', async () => {
    get.mockResolvedValue(vehicle())
    profileState.profile.roles = ['MechanicPreparer']

    try {
      renderScan()

      await userEvent.type(screen.getByLabelText('Code du véhicule'), 'STK-22418')
      await userEvent.click(screen.getByRole('button', { name: 'Rechercher' }))
      await screen.findByText('Véhicule trouvé')

      const options = screen.getByLabelText('Statut')
      expect(options).toHaveTextContent('Prêt à vendre')
      expect(options).not.toHaveTextContent('Réservé')
      expect(options).not.toHaveTextContent('Vendu')
    } finally {
      profileState.profile.roles = ['Director']
    }
  })
})
