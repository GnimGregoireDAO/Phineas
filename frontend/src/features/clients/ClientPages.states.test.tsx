import { screen } from '@testing-library/react'
import { Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createFakeApiClient, pending, problem, renderWithProviders } from '../../test/utils'
import ClientDetailPage from './ClientDetailPage'
import ClientEditPage from './ClientEditPage'
import ClientListPage from './ClientListPage'
import { clientMessages } from './messages'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

describe('client screens states', () => {
  beforeEach(() => {
    client.get.mockReset()
  })

  it('shows the loading state of the client directory', () => {
    client.get.mockReturnValue(pending())

    renderWithProviders(<ClientListPage />, { route: '/clients', roles: ['SalesAdvisor'] })

    expect(screen.getByText(clientMessages.loading)).toBeInTheDocument()
  })

  it('shows the forbidden page when the profile request answers 403', async () => {
    client.get.mockRejectedValue(problem(403))

    renderWithProviders(
      <Routes>
        <Route element={<ClientDetailPage />} path="/clients/:clientId" />
      </Routes>,
      { route: '/clients/c1', roles: ['SalesAdvisor'] },
    )

    expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
  })

  it('shows the forbidden page when the edit form cannot load the client', async () => {
    client.get.mockRejectedValue(problem(403))

    renderWithProviders(
      <Routes>
        <Route element={<ClientEditPage />} path="/clients/:clientId/edit" />
      </Routes>,
      { route: '/clients/c1/edit', roles: ['SalesAdvisor'] },
    )

    expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
  })
})