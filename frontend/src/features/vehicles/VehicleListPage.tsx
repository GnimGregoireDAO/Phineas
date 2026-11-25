import i18n from '../../i18n'
import { Link } from 'react-router-dom'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import EmptyState from '../../shared/ui/EmptyState'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import { ApiError } from '../../shared/api/ApiError'
import Pagination from './components/Pagination'
import VehicleFilters from './components/VehicleFilters'
import VehicleTable from './components/VehicleTable'
import { useCurrentProfile } from '../auth/currentProfile'
import { messages } from './messages'
import { useVehicleSearch, INVENTORY_PAGE_SIZE } from './useVehicleSearch'

function VehicleListPage() {
  const { state, reload, filters } = useVehicleSearch()
  const { hasRole } = useCurrentProfile()
  const canCreate = hasRole('Director', 'SalesAdvisor')

  return (
    <div className="vehicle-page">
      <nav aria-label={i18n.t('breadcrumb')} className="breadcrumb">
        <Link to="/dashboard">{messages.breadcrumbHome}</Link>
        <span aria-hidden="true">›</span>
        <span aria-current="page">{messages.breadcrumbInventory}</span>
      </nav>

      <header className="vehicle-heading">
        <h1>{messages.title}</h1>
        {state.status === 'ready' ? <p>{messages.subtitle(state.data.totalCount)}</p> : null}
        {canCreate ? (
          <p className="vehicle-heading-action">
            <Link className="vehicle-create-link" to="/vehicles/new">
              {messages.addVehicle}
            </Link>
          </p>
        ) : null}
      </header>

      <VehicleFilters
        descending={filters.descending}
        onDescendingChange={filters.onDescendingChange}
        onSearchChange={filters.onSearchChange}
        onSortByChange={filters.onSortByChange}
        onStatusChange={filters.onStatusChange}
        searchInput={filters.searchInput}
        sortBy={filters.sortBy}
        status={filters.status}
      />

      {state.status === 'loading' ? <LoadingState message={messages.loading} /> : null}

      {state.status === 'error' && state.error instanceof ApiError && state.error.status === 403 ? (
        <ForbiddenPage />
      ) : null}

      {state.status === 'error'
        && !(state.error instanceof ApiError && state.error.status === 403) ? (
        <ErrorState
          headingLevel="h2"
          message={state.error.message}
          onRetry={reload}
          title={messages.errorTitle}
        />
      ) : null}

      {state.status === 'ready' && state.data.items.length === 0 ? (
        <EmptyState message={messages.emptyMessage} title={messages.emptyTitle} />
      ) : null}

      {state.status === 'ready' && state.data.items.length > 0 ? (
        <>
          <VehicleTable vehicles={state.data.items} />
          <Pagination
            onPageChange={filters.onPageChange}
            page={state.data.page}
            pageSize={INVENTORY_PAGE_SIZE}
            totalCount={state.data.totalCount}
          />
        </>
      ) : null}
    </div>
  )
}

export default VehicleListPage
