import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { RouterProvider, createMemoryRouter, useParams } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import { createFakeApiClient } from '../../test/utils'
import TransactionCreatePage from './TransactionCreatePage'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

function DetailProbe() {
  const { transactionId } = useParams()
  return <p>Transaction {transactionId}</p>
}

function renderCreate(entry = '/transactions/new') {
  const router = createMemoryRouter(
    [
      { path: '/transactions/new', element: <TransactionCreatePage /> },
      { path: '/transactions/:transactionId', element: <DetailProbe /> },
    ],
    { initialEntries: [entry] },
  )
  render(<RouterProvider router={router} />)
  return router
}

function respondWithOptions() {
  client.get.mockImplementation((path: string) => {
    if (path.startsWith('/clients')) {
      return Promise.resolve({
        items: [{ id: 'c1', name: 'Client Alpha', email: 'alpha@example.com' }],
        page: 1,
        pageSize: 100,
        totalCount: 1,
      })
    }

    if (path.includes('status=Available')) {
      return Promise.resolve({
        items: [{ id: 'v1', make: 'Honda', model: 'Civic', year: 2022, status: 'Available' }],
        page: 1,
        pageSize: 100,
        totalCount: 1,
      })
    }

    return Promise.resolve({ items: [], page: 1, pageSize: 100, totalCount: 0 })
  })
}

describe('TransactionCreatePage', () => {
  beforeEach(() => {
    client.get.mockReset()
    client.post.mockReset()
    respondWithOptions()
  })

  it('creates a direct sale then opens it', async () => {
    const user = userEvent.setup()
    client.post.mockResolvedValue({ id: 't9' })
    renderCreate()

    await screen.findByRole('option', { name: /Client Alpha/ })
    await user.selectOptions(screen.getByLabelText('Client'), 'c1')
    await user.selectOptions(screen.getByLabelText('Véhicule'), 'v1')
    await user.type(screen.getByLabelText('Montant total ($)'), '25000')
    await user.click(screen.getByRole('button', { name: 'Créer la transaction' }))

    expect(await screen.findByText('Transaction t9')).toBeInTheDocument()
    expect(client.post).toHaveBeenCalledWith('/transactions', {
      body: { clientId: 'c1', vehicleId: 'v1', kind: 'Direct', amount: 25000, financing: null },
    })
  })

  it('shows the financing terms only for a financing transaction', async () => {
    const user = userEvent.setup()
    renderCreate()
    await screen.findByRole('option', { name: /Client Alpha/ })

    expect(screen.queryByLabelText('Prêteur')).not.toBeInTheDocument()

    await user.click(screen.getByLabelText('Financement'))

    expect(screen.getByLabelText('Prêteur')).toBeInTheDocument()
    expect(screen.getByLabelText('Durée (mois)')).toBeInTheDocument()
  })

  it('pre-selects the vehicle passed in the address', async () => {
    renderCreate('/transactions/new?vehicleId=v1')

    await screen.findByRole('option', { name: /Client Alpha/ })

    expect(screen.getByLabelText('Véhicule')).toHaveValue('v1')
  })

  it('blocks an incomplete form', async () => {
    const user = userEvent.setup()
    renderCreate()
    await screen.findByRole('option', { name: /Client Alpha/ })

    await user.click(screen.getByRole('button', { name: 'Créer la transaction' }))

    expect(await screen.findByText('Choisissez un client.')).toBeInTheDocument()
    expect(screen.getByLabelText('Client')).toHaveAttribute('aria-invalid', 'true')
    expect(client.post).not.toHaveBeenCalled()
  })

  it('shows the API conflict in a banner and stays on the form', async () => {
    const user = userEvent.setup()
    client.post.mockRejectedValue(new ApiError(409, 'Ce véhicule a déjà une transaction en attente.'))
    const router = renderCreate('/transactions/new?clientId=c1&vehicleId=v1')
    await screen.findByRole('option', { name: /Client Alpha/ })

    await user.type(screen.getByLabelText('Montant total ($)'), '25000')
    await user.click(screen.getByRole('button', { name: 'Créer la transaction' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Ce véhicule a déjà une transaction en attente.')
    expect(router.state.location.pathname).toBe('/transactions/new')
  })
})