import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createFakeApiClient, pending, problem, renderWithProviders } from '../../test/utils'
import { messages } from './messages'
import VehicleListPage from './VehicleListPage'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0 }

describe('VehicleListPage access and states', () => {
  beforeEach(() => {
    client.get.mockReset()
  })

  it('shows the loading state while the inventory is requested', () => {
    client.get.mockReturnValue(pending())

    renderWithProviders(<VehicleListPage />, { route: '/vehicles' })

    expect(screen.getByText(messages.loading)).toBeInTheDocument()
  })

  it('shows the forbidden page when the API answers 403', async () => {
    client.get.mockRejectedValue(problem(403))

    renderWithProviders(<VehicleListPage />, { route: '/vehicles' })

    expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
  })

  it('offers the add action to a Sales Advisor', async () => {
    client.get.mockResolvedValue(emptyPage)

    renderWithProviders(<VehicleListPage />, { route: '/vehicles', roles: ['SalesAdvisor'] })

    expect(await screen.findByRole('link', { name: messages.addVehicle })).toHaveAttribute('href', '/vehicles/new')
  })

  it('hides the add action from a Mechanic/Preparer', async () => {
    client.get.mockResolvedValue(emptyPage)

    renderWithProviders(<VehicleListPage />, { route: '/vehicles', roles: ['MechanicPreparer'] })

    expect(await screen.findByText(messages.emptyTitle)).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: messages.addVehicle })).not.toBeInTheDocument()
  })
})