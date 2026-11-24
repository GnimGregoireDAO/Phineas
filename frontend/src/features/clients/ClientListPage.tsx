import { Link } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import EmptyState from '../../shared/ui/EmptyState'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import ClientBreadcrumbs from './components/ClientBreadcrumbs'
import ClientPagination from './components/ClientPagination'
import ClientTable from './components/ClientTable'
import { clientMessages } from './messages'
import { CLIENT_PAGE_SIZE, useClientSearch } from './useClientSearch'

function ClientListPage() {
    const { state, reload, searchInput, onSearchChange, onPageChange } = useClientSearch()

    if (state.status === 'error' && state.error instanceof ApiError && state.error.status === 403) {
        return <ForbiddenPage />
    }

    return (
        <div className="vehicle-page">
            <ClientBreadcrumbs trail={[{ label: clientMessages.breadcrumbClients }]} />

            <header className="vehicle-heading">
                <h1>{clientMessages.title}</h1>
                {state.status === 'ready' ? <p>{clientMessages.subtitle(state.data.totalCount)}</p> : null}
                <p className="vehicle-heading-action">
                    <Link className="vehicle-create-link" to="/clients/new">
                        {clientMessages.addClient}
                    </Link>
                </p>
            </header>

            <form className="vehicle-filters" onSubmit={(event) => event.preventDefault()} role="search">
                <div className="vehicle-filter-field vehicle-filter-search">
                    <label htmlFor="client-search">{clientMessages.searchLabel}</label>
                    <input
                        autoComplete="off"
                        id="client-search"
                        onChange={(event) => onSearchChange(event.target.value)}
                        placeholder={clientMessages.searchPlaceholder}
                        type="search"
                        value={searchInput}
                    />
                </div>
            </form>

            {state.status === 'loading' ? <LoadingState message={clientMessages.loading} /> : null}

            {state.status === 'error' ? (
                <ErrorState
                    headingLevel="h2"
                    message={state.error.message}
                    onRetry={reload}
                    title={clientMessages.errorTitle}
                />
            ) : null}

            {state.status === 'ready' && state.data.items.length === 0 ? (
                <EmptyState message={clientMessages.emptyMessage} title={clientMessages.emptyTitle} />
            ) : null}

            {state.status === 'ready' && state.data.items.length > 0 ? (
                <>
                    <ClientTable clients={state.data.items} />
                    <ClientPagination
                        onPageChange={onPageChange}
                        page={state.data.page}
                        pageSize={CLIENT_PAGE_SIZE}
                        totalCount={state.data.totalCount}
                    />
                </>
            ) : null}
        </div>
    )
}

export default ClientListPage