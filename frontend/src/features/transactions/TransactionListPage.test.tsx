import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createFakeApiClient, problem, renderWithProviders } from '../../test/utils'
import TransactionListPage from './TransactionListPage'
import type { PagedResult, Transaction } from './types'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

function transaction(overrides: Partial<Transaction> = {}): Transaction {
  return {
    id: 't1',
    kind: 'Direct',
    status: 'Pending',
    clientId: 'c1',
    clientName: 'Client Alpha',
    vehicleId: 'v1',
    vehicleLabel: '2022 Honda Civic',
    totalAmount: 25000,
    createdByUserId: 'u2',
    createdAt: '2026-11-20T15:00:00Z',
    decidedByUserId: null,
    decisionAt: null,
    rejectionReason: null,
    payment: { method: 'StripeCard', isPaid: false, paidAt: null },
    financing: null,
    ...overrides,
  }
}

function page(items: Transaction[]): PagedResult<Transaction> {
  return { items, page: 1, pageSize: 20, totalCount: items.length }
}

describe('TransactionListPage', () => {
  beforeEach(() => {
    client.get.mockReset()
  })

  it('lists transactions with their status and payment', async () => {
    client.get.mockResolvedValue(
      page([
        transaction(),
        transaction({
          id: 't2',
          kind: 'Financing',
          status: 'Approved',
          clientName: 'Client Beta',
          payment: null,
          financing: { downPayment: 5000, termMonths: 60, interestRate: 6.99, lender: 'Banque' },
        }),
      ]),
    )

    renderWithProviders(<TransactionListPage />, { route: '/transactions' })

    const table = await screen.findByRole('table')
    expect(within(table).getByText('Client Alpha')).toBeInTheDocument()
    expect(within(table).getByText('Client Beta')).toBeInTheDocument()
    expect(within(table).getByText('En attente')).toBeInTheDocument()
    expect(within(table).getByText('Approuvée')).toBeInTheDocument()
    expect(within(table).getByText('Non payée')).toBeInTheDocument()
    expect(within(table).getByText('Financement')).toBeInTheDocument()
    expect(client.get).toHaveBeenCalledWith('/transactions?page=1&pageSize=20', expect.anything())
  })

  it('filters by status', async () => {
    client.get.mockResolvedValue(page([transaction()]))
    renderWithProviders(<TransactionListPage />, { route: '/transactions' })
    await screen.findByRole('table')

    await userEvent.selectOptions(screen.getByLabelText('Statut'), 'Approved')

    await waitFor(() =>
      expect(client.get).toHaveBeenCalledWith('/transactions?status=Approved&page=1&pageSize=20', expect.anything()),
    )
  })

  it('shows the empty state', async () => {
    client.get.mockResolvedValue(page([]))

    renderWithProviders(<TransactionListPage />, { route: '/transactions' })

    expect(await screen.findByText('Aucune transaction')).toBeInTheDocument()
  })

  it('shows the forbidden page on 403', async () => {
    client.get.mockRejectedValue(problem(403))

    renderWithProviders(<TransactionListPage />, { route: '/transactions' })

    expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
  })
})