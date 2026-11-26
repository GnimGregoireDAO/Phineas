import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import { useCurrentProfile } from '../auth/currentProfile'
import ClientBreadcrumbs from '../clients/components/ClientBreadcrumbs'
import DocumentPanel from '../documents/components/DocumentPanel'
import { getTransaction } from './api'
import DecisionPanel from './components/DecisionPanel'
import PaymentPanel from './components/PaymentPanel'
import { TransactionStatusBadge } from './components/TransactionBadges'
import { formatDateTime, formatMoney, formatRate } from './format'
import { transactionMessages as m } from './messages'
import type { Transaction } from './types'
import '../clients/clients.css'
import './transactions.css'

function TransactionDetailPage() {
  const { transactionId = '' } = useParams()
  const api = useApiClient()
  const { state, hasRole } = useCurrentProfile()
  const resource = useApiResource((signal) => getTransaction(api, transactionId, signal), [api, transactionId])
  const [decided, setDecided] = useState<Transaction>()

  if (resource.status === 'loading') {
    return <LoadingState message={m.detailLoading} />
  }

  if (resource.status === 'error') {
    const status = resource.error instanceof ApiError ? resource.error.status : 0

    if (status === 403) {
      return <ForbiddenPage />
    }

    const notFound = status === 404

    return (
      <div className="vehicle-page">
        <ErrorState
          headingLevel="h1"
          message={notFound ? m.notFoundMessage : resource.error.message}
          onRetry={resource.reload}
          title={notFound ? m.notFoundTitle : m.detailErrorTitle}
        />
        <p className="vehicle-back">
          <Link to="/transactions">{m.backToTransactions}</Link>
        </p>
      </div>
    )
  }

  const transaction = decided && decided.id === resource.data.id ? decided : resource.data
  const isPending = transaction.status === 'Pending'
  const canDecide = isPending && state.status === 'ready' && hasRole('Director')
  const canPay =
    isPending && transaction.kind === 'Direct' && transaction.payment !== null && !transaction.payment.isPaid

  return (
    <div className="vehicle-page">
      <ClientBreadcrumbs
        trail={[{ label: m.breadcrumbTransactions, to: '/transactions' }, { label: transaction.vehicleLabel }]}
      />

      <header className="vehicle-heading">
        <h1>{m.detailTitle(transaction.vehicleLabel)}</h1>
        <div className="vehicle-heading-actions">
          <TransactionStatusBadge status={transaction.status} />
        </div>
      </header>

      <section className="panel">
        <dl className="client-details">
          <div>
            <dt>{m.fieldClient}</dt>
            <dd>
              <Link to={`/clients/${transaction.clientId}`}>{transaction.clientName}</Link>
            </dd>
          </div>
          <div>
            <dt>{m.fieldVehicle}</dt>
            <dd>
              <Link to={`/vehicles/${transaction.vehicleId}`}>{transaction.vehicleLabel}</Link>
            </dd>
          </div>
          <div>
            <dt>{m.fieldKind}</dt>
            <dd>{m.kind[transaction.kind]}</dd>
          </div>
          <div>
            <dt>{m.fieldAmount}</dt>
            <dd>{formatMoney(transaction.totalAmount)}</dd>
          </div>
          <div>
            <dt>{m.fieldCreatedAt}</dt>
            <dd>{formatDateTime(transaction.createdAt)}</dd>
          </div>
          {transaction.payment ? (
            <div>
              <dt>{m.fieldPayment}</dt>
              <dd>
                {transaction.payment.isPaid && transaction.payment.paidAt
                  ? m.payment.paidOn(formatDateTime(transaction.payment.paidAt))
                  : m.unpaid}
              </dd>
            </div>
          ) : null}
          {transaction.decisionAt ? (
            <div>
              <dt>{m.fieldDecisionAt}</dt>
              <dd>{formatDateTime(transaction.decisionAt)}</dd>
            </div>
          ) : null}
          {transaction.rejectionReason ? (
            <div className="client-details-wide">
              <dt>{m.fieldRejectionReason}</dt>
              <dd>{transaction.rejectionReason}</dd>
            </div>
          ) : null}
        </dl>
      </section>

      {transaction.financing ? (
        <section aria-labelledby="transaction-financing-title" className="panel transaction-panel">
          <h2 id="transaction-financing-title">{m.financingTitle}</h2>
          <dl className="client-details">
            <div>
              <dt>{m.fieldDownPayment}</dt>
              <dd>{formatMoney(transaction.financing.downPayment)}</dd>
            </div>
            <div>
              <dt>{m.fieldTermMonths}</dt>
              <dd>{m.months(transaction.financing.termMonths)}</dd>
            </div>
            <div>
              <dt>{m.fieldInterestRate}</dt>
              <dd>{formatRate(transaction.financing.interestRate)}</dd>
            </div>
            <div>
              <dt>{m.fieldLender}</dt>
              <dd>{transaction.financing.lender}</dd>
            </div>
          </dl>
        </section>
      ) : null}

      {canPay ? (
        <PaymentPanel
          amount={transaction.totalAmount}
          onRefresh={() => {
            setDecided(undefined)
            resource.reload()
          }}
          transactionId={transaction.id}
        />
      ) : null}

      {canDecide ? <DecisionPanel onDecided={setDecided} transactionId={transaction.id} /> : null}

      <DocumentPanel parentId={transaction.id} parentType="transaction" />

      <p className="vehicle-back">
        <Link to="/transactions">{m.backToTransactions}</Link>
      </p>
    </div>
  )
}

export default TransactionDetailPage