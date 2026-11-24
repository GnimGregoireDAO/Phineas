import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { act } from '@testing-library/react'
import { ApiError } from '../../shared/api/ApiError'
import type { RoleName } from '../../shared/roles'
import { CurrentProfileContext } from '../auth/currentProfile'
import DashboardPage from './DashboardPage'
import type { DashboardSummary } from './types'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

// The hub connection itself is covered by useVehicleStatusHub.test.tsx: here we
// only need the state and the callbacks the page wires up.
const hubHarness = vi.hoisted(() => ({
  callbacks: {
    onReconnected: undefined as (() => void) | undefined,
    onStatusChanged: undefined as (() => void) | undefined,
  },
  state: 'connected' as string,
}))

vi.mock('./useVehicleStatusHub', () => ({
  useVehicleStatusHub: (callbacks: {
    onReconnected?: () => void
    onStatusChanged?: () => void
  }) => {
    hubHarness.callbacks.onReconnected = callbacks.onReconnected
    hubHarness.callbacks.onStatusChanged = callbacks.onStatusChanged

    return hubHarness.state
  },
}))

function renderDashboard(roles: RoleName[] = ['Director']) {
  const state = {
    status: 'ready' as const,
    profile: {
      id: '1',
      email: 'jane@example.com',
      displayName: 'Jane Doe',
      isActive: true,
      roles,
    },
  }

  render(
    <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
      <MemoryRouter>
        <DashboardPage />
      </MemoryRouter>
    </CurrentProfileContext.Provider>,
  )
}

const summary: DashboardSummary = {
  totalVehicles: 3,
  vehiclesByStatus: [
    { status: 'Available', count: 2 },
    { status: 'Sold', count: 1 },
  ],
  recentStatusChanges: [
    {
      vehicleId: 'v1',
      vehicleLabel: '2020 Honda Civic',
      previousStatus: 'Cleaning',
      newStatus: 'Available',
      changedAt: new Date().toISOString(),
      changedByName: 'Marc',
    },
  ],
}

describe('DashboardPage', () => {
  beforeEach(() => {
    get.mockReset()
    hubHarness.state = 'connected'
    hubHarness.callbacks.onReconnected = undefined
    hubHarness.callbacks.onStatusChanged = undefined
  })

  it('shows counts and links each card to the filtered inventory', async () => {
    get.mockResolvedValue(summary)
    renderDashboard()

    const available = await screen.findByRole('link', { name: /Prêt à vendre/ })

    expect(available).toHaveAttribute('href', '/vehicles?status=Available')
    expect(available).toHaveTextContent('2')
    expect(screen.getByText('Marc')).toBeInTheDocument()
  })

  it('shows an empty state without vehicles', async () => {
    get.mockResolvedValue({ totalVehicles: 0, vehiclesByStatus: [], recentStatusChanges: [] })
    renderDashboard()

    expect(await screen.findByText('Aucun véhicule en inventaire')).toBeInTheDocument()
    expect(screen.getByText('Aucun changement récent')).toBeInTheDocument()
  })

  it('shows an error and retries', async () => {
    get.mockRejectedValueOnce(new ApiError(500, 'Erreur serveur'))
    get.mockResolvedValueOnce(summary)
    renderDashboard()

    expect(await screen.findByRole('alert')).toHaveTextContent('Erreur serveur')
    await userEvent.click(screen.getByRole('button', { name: 'Réessayer' }))

    await waitFor(() => expect(screen.getByText('Vendu')).toBeInTheDocument())
    expect(get).toHaveBeenCalledTimes(2)
  })

  it('hides "Ajouter un véhicule" from a mechanic', async () => {
    get.mockResolvedValue(summary)
    renderDashboard(['MechanicPreparer'])

    await screen.findByText('Vendu')

    expect(screen.queryByText('Ajouter un véhicule')).not.toBeInTheDocument()
    expect(screen.getByText('Scanner un code QR')).toBeInTheDocument()
  })

  it('offers "Ajouter un véhicule" to a sales advisor', async () => {
    get.mockResolvedValue(summary)
    renderDashboard(['SalesAdvisor'])

    expect(await screen.findByText('Ajouter un véhicule')).toBeInTheDocument()
  })

  it('refetches the summary after a status event, at most once per second', async () => {
    get.mockResolvedValue(summary)
    renderDashboard()

    await screen.findByText('2020 Honda Civic')

    act(() => {
      hubHarness.callbacks.onStatusChanged?.()
      hubHarness.callbacks.onStatusChanged?.()
    })

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })

  it('refetches after a reconnect', async () => {
    get.mockResolvedValue(summary)
    renderDashboard()

    await screen.findByText('2020 Honda Civic')

    act(() => hubHarness.callbacks.onReconnected?.())

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })

  it('warns and offers a manual reload when live updates are interrupted', async () => {
    get.mockResolvedValue(summary)
    hubHarness.state = 'disconnected'
    renderDashboard()

    expect(
      await screen.findByText('Mises à jour en direct interrompues.'),
    ).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Recharger maintenant' }))

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })
})
