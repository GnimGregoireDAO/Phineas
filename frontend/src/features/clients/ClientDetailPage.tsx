import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import { getClient } from './api'
import DocumentPanel from '../documents/components/DocumentPanel'
import ClientBreadcrumbs from './components/ClientBreadcrumbs'
import { clientMessages } from './messages'
import { transactionMessages } from '../transactions/messages'
import './clients.css'

function ClientDetailPage() {
    const { clientId = '' } = useParams()
    const api = useApiClient()
    const resource = useApiResource((signal) => getClient(api, clientId, signal), [api, clientId])

    if (resource.status === 'loading') {
        return <LoadingState message={clientMessages.detailLoading} />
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
                    message={notFound ? clientMessages.notFoundMessage : resource.error.message}
                    onRetry={resource.reload}
                    title={notFound ? clientMessages.notFoundTitle : clientMessages.detailErrorTitle}
                />
                <p className="vehicle-back">
                    <Link to="/clients">{clientMessages.backToClients}</Link>
                </p>
            </div>
        )
    }

    const profile = resource.data

    return (
        <div className="vehicle-page">
            <ClientBreadcrumbs
                trail={[{ label: clientMessages.breadcrumbClients, to: '/clients' }, { label: profile.name }]}
            />

            <header className="vehicle-heading">
                <h1>{profile.name}</h1>
                <p className="vehicle-heading-action">
                    <Link className="vehicle-create-link" to={`/clients/${profile.id}/edit`}>
                        {clientMessages.editAction}
                    </Link>
                </p>
            </header>

            <section className="panel">
                <dl className="client-details">
                    <div>
                        <dt>{clientMessages.fieldEmail}</dt>
                        <dd>{profile.email}</dd>
                    </div>
                    <div>
                        <dt>{clientMessages.fieldPhone}</dt>
                        <dd>{profile.phone ?? clientMessages.notProvided}</dd>
                    </div>
                    <div className="client-details-wide">
                        <dt>{clientMessages.fieldAddress}</dt>
                        <dd>{profile.address ?? clientMessages.notProvided}</dd>
                    </div>
                </dl>
            </section>

      <p className="vehicle-heading-action">
                <Link className="vehicle-create-link" to={`/transactions/new?clientId=${profile.id}`}>
                    {transactionMessages.sellAction}
                </Link>
            </p>

            <DocumentPanel parentId={profile.id} parentType="client" />

            <p className="vehicle-back">
                <Link to="/clients">{clientMessages.backToClients}</Link>
            </p>
        </div>
    )
}

export default ClientDetailPage