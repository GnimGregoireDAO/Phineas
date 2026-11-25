import { Link, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import EmptyState from '../../shared/ui/EmptyState'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import ClientBreadcrumbs from '../clients/components/ClientBreadcrumbs'
import ClientPagination from '../clients/components/ClientPagination'
import { searchTransactions, TRANSACTION_PAGE_SIZE } from './api'
import TransactionTable from './components/TransactionTable'
import { transactionMessages as m } from './messages'
import { TRANSACTION_STATUSES } from './types'
import './transactions.css'

function TransactionListPage() {
  const api = useApiClient()
  const [searchParams, setSearchParams] = useSearchParams()
  const rawStatus = searchParams.get('status')
  const status = TRANSACTION_STATUSES.find((value) => value === rawStatus)
  const parsedPage = Number.parseInt(searchParams.get('page') ?? '1', 10)
  const page = Number.isInteger(parsedPage) && parsedPage > 0 ? parsedPage : 1
  const resource = useApiResource(
    (signal) => searchTransactions(api, { status, page, pageSize: TRANSACTION_PAGE_SIZE }, signal),
    [api, status, page],
  )

  function updateParams(patch: Record<string, string | undefined>) {
    setSearchParams(
      (current) => {
        const next = new URLSearchParams(current)

        for (const [key, value] of Object.entries(patch)) {
          if (value === undefined || value === '') {
            next.delete(key)
          } else {
            next.set(key, value)
          }
        }

        return next
      },
      { replace: true },
    )
  }

  if (resource.status === 'error' && resource.error instanceof ApiError && resource.error.status === 403) {
    return <ForbiddenPage />
  }

  return (
    <div className="vehicle-page">
      <ClientBreadcrumbs trail={[{ label: m.breadcrumbTransactions }]} />

      <header className="vehicle-heading">
        <h1>{m.title}</h1>
        {resource.status === 'ready' ? <p>{m.subtitle(resource.data.totalCount)}</p> : null}
        <p className="vehicle-heading-action">
          <Link className="vehicle-create-link" to="/transactions/new">
            {m.newTransaction}
          </Link>
        </p>
      </header>

      <form className="vehicle-filters" onSubmit={(event) => event.preventDefault()}>
        <div className="vehicle-filter-field">
          <label htmlFor="transaction-status">{m.statusFilterLabel}</label>
          <select
            id="transaction-status"
            onChange={(event) => updateParams({ status: event.target.value || undefined, page: undefined })}
            value={status ?? ''}
          >
            <option value="">{m.statusAll}</option>
            {TRANSACTION_STATUSES.map((value) => (
              <option key={value} value={value}>
                {m.status[value]}
              </option>
            ))}
          </select>
        </div>
      </form>

      {resource.status === 'loading' ? <LoadingState message={m.loading} /> : null}

      {resource.status === 'error' ? (
        <ErrorState headingLevel="h2" message={resource.error.message} onRetry={resource.reload} title={m.errorTitle} />
      ) : null}

      {resource.status === 'ready' && resource.data.items.length === 0 ? (
        <EmptyState message={m.emptyMessage} title={m.emptyTitle} />
      ) : null}

      {resource.status === 'ready' && resource.data.items.length > 0 ? (
        <>
          <TransactionTable transactions={resource.data.items} />
          <ClientPagination
            onPageChange={(next) => updateParams({ page: next > 1 ? String(next) : undefined })}
            page={resource.data.page}
            pageSize={TRANSACTION_PAGE_SIZE}
            totalCount={resource.data.totalCount}
          />
        </>
      ) : null}
    </div>
  )
}

export default TransactionListPage