import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ForbiddenPage from '../../shared/routing/ForbiddenPage'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import { getClient, updateClient } from './api'
import type { ClientFormValues } from './clientSchema'
import ClientBreadcrumbs from './components/ClientBreadcrumbs'
import ClientForm from './components/ClientForm'
import { clientMessages } from './messages'
import { toClientServerErrors } from './serverErrors'
import type { Client, ClientInput } from './types'

function toFormValues(client: Client): ClientFormValues {
    return {
        name: client.name,
        email: client.email,
        phone: client.phone ?? '',
        address: client.address ?? '',
    }
}

function ClientEditPage() {
    const { clientId = '' } = useParams()
    const api = useApiClient()
    const navigate = useNavigate()
    const resource = useApiResource((signal) => getClient(api, clientId, signal), [api, clientId])
    const [submitting, setSubmitting] = useState(false)
    const [serverErrors, setServerErrors] = useState<Record<string, string>>({})
    const [banner, setBanner] = useState<string>()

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

    async function handleSubmit(input: ClientInput) {
        setSubmitting(true)
        setBanner(undefined)
        setServerErrors({})

        try {
            await updateClient(api, profile.id, input)
            navigate(`/clients/${profile.id}`)
        } catch (error) {
            if (error instanceof ApiError) {
                const mapped = toClientServerErrors(error)

                if (Object.keys(mapped).length > 0) {
                    setServerErrors(mapped)
                } else {
                    setBanner(error.detail)
                }
            } else {
                setBanner(clientMessages.bannerTitle)
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className="vehicle-page">
            <ClientBreadcrumbs
                trail={[
                    { label: clientMessages.breadcrumbClients, to: '/clients' },
                    { label: profile.name, to: `/clients/${profile.id}` },
                    { label: clientMessages.editAction },
                ]}
            />

            <header className="vehicle-heading">
                <h1>{clientMessages.editTitle(profile.name)}</h1>
            </header>

            {banner ? (
                <p className="form-banner" role="alert">
                    {banner}
                </p>
            ) : null}

            <section className="panel">
                <ClientForm
                    cancelTo={`/clients/${profile.id}`}
                    initialValues={toFormValues(profile)}
                    onSubmit={handleSubmit}
                    serverErrors={serverErrors}
                    submitLabel={clientMessages.form.submitEdit}
                    submitting={submitting}
                />
            </section>
        </div>
    )
}

export default ClientEditPage