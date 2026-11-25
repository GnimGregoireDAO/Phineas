import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ReactNode } from 'react'
import { Route, Routes } from 'react-router-dom'
import { loadStripe } from '@stripe/stripe-js'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoleName } from '../../shared/roles'
import { createFakeApiClient, problem, renderWithProviders } from '../../test/utils'
import TransactionDetailPage from './TransactionDetailPage'
import type { Transaction } from './types'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

vi.mock('@stripe/stripe-js', () => ({
  loadStripe: vi.fn(() => Promise.resolve(null)),
}))

vi.mock('@stripe/react-stripe-js', () => ({
  Elements: ({ children }: { children: ReactNode }) => <div>{children}</div>,
  PaymentElement: () => <div>Formulaire Stripe</div>,
  useStripe: () => null,
  useElements: () => null,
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

function respondWith(value: Transaction | Error) {
  client.get.mockImplementation((path: string) => {
    if (path === '/transactions/t1') {
      return value instanceof Error ? Promise.reject(value) : Promise.resolve(value)
    }

    return Promise.resolve({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  })
}

function renderDetail(roles: RoleName[] = ['Director']) {
  return renderWithProviders(
    <Routes>
      <Route element={<TransactionDetailPage />} path="/transactions/:transactionId" />
    </Routes>,
    { route: '/transactions/t1', roles },
  )
}

describe('TransactionDetailPage', () => {
  beforeEach(() => {
    client.get.mockReset()
    client.post.mockReset()
    vi.mocked(loadStripe).mockClear()
  })

  it('lets the director approve a pending transaction', async () => {
    const user = userEvent.setup()
    respondWith(transaction())
    client.post.mockResolvedValue(transaction({ status: 'Approved', decisionAt: '2026-11-21T10:00:00Z' }))
    renderDetail()

    await user.click(await screen.findByRole('button', { name: 'Approuver' }))

    expect(client.post).toHaveBeenCalledWith('/transactions/t1/approve')
    expect(await screen.findByText('Approuvée')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approuver' })).not.toBeInTheDocument()
  })

  it('requires a reason before rejecting', async () => {
    const user = userEvent.setup()
    respondWith(transaction())
    renderDetail()

    await user.click(await screen.findByRole('button', { name: 'Rejeter' }))

    expect(await screen.findByText('Le motif du rejet est obligatoire.')).toBeInTheDocument()
    expect(client.post).not.toHaveBeenCalled()

    client.post.mockResolvedValue(transaction({ status: 'Rejected', rejectionReason: 'Dossier incomplet' }))
    await user.type(screen.getByLabelText('Motif du rejet'), 'Dossier incomplet')
    await user.click(screen.getByRole('button', { name: 'Rejeter' }))

    expect(client.post).toHaveBeenCalledWith('/transactions/t1/reject', { body: { reason: 'Dossier incomplet' } })
    expect(await screen.findByText('Rejetée')).toBeInTheDocument()
    expect(screen.getByText('Dossier incomplet')).toBeInTheDocument()
  })

  it('hides the decision panel from a sales advisor', async () => {
    respondWith(transaction())
    renderDetail(['SalesAdvisor'])

    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent('2022 Honda Civic')
    expect(screen.queryByRole('button', { name: 'Approuver' })).not.toBeInTheDocument()
  })

  it('explains that card payment is not enabled yet', async () => {
    const user = userEvent.setup()
    respondWith(transaction())
    client.post.mockRejectedValue(problem(503))
    renderDetail(['SalesAdvisor'])

    await user.click(await screen.findByRole('button', { name: 'Payer par carte' }))

    expect(client.post).toHaveBeenCalledWith('/transactions/t1/payment-session')
    expect(
      await screen.findByText('Le paiement par carte n’est pas encore activé pour cette concession.'),
    ).toBeInTheDocument()
  })

  it('opens the Stripe card form with the publishable key returned by the API', async () => {
    const user = userEvent.setup()
    respondWith(transaction())
    client.post.mockResolvedValue({
      clientSecret: 'pi_1_secret_2',
      publishableKey: 'pk_test_123',
      amountInCents: 2500000,
      currency: 'cad',
    })
    renderDetail(['SalesAdvisor'])

    await user.click(await screen.findByRole('button', { name: 'Payer par carte' }))

    expect(await screen.findByText('Formulaire Stripe')).toBeInTheDocument()
    expect(loadStripe).toHaveBeenCalledWith('pk_test_123')
  })

  it('does not offer payment for a paid sale', async () => {
    respondWith(transaction({ payment: { method: 'StripeCard', isPaid: true, paidAt: '2026-11-21T09:00:00Z' } }))
    renderDetail(['SalesAdvisor'])

    await screen.findByRole('heading', { level: 1 })

    expect(screen.queryByRole('button', { name: 'Payer par carte' })).not.toBeInTheDocument()
  })

  it('shows not found for an unknown transaction', async () => {
    respondWith(problem(404))
    renderDetail()

    expect(await screen.findByText('Transaction introuvable')).toBeInTheDocument()
  })
})