import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { createClient } from './api'
import { emptyClientFormValues } from './clientSchema'
import ClientBreadcrumbs from './components/ClientBreadcrumbs'
import ClientForm from './components/ClientForm'
import { clientMessages } from './messages'
import { toClientServerErrors } from './serverErrors'
import type { ClientInput } from './types'

function ClientCreatePage() {
    const api = useApiClient()
    const navigate = useNavigate()
    const [submitting, setSubmitting] = useState(false)
    const [serverErrors, setServerErrors] = useState<Record<string, string>>({})
    const [banner, setBanner] = useState<string>()

    async function handleSubmit(input: ClientInput) {
        setSubmitting(true)
        setBanner(undefined)
        setServerErrors({})

        try {
            const created = await createClient(api, input)
            navigate(`/clients/${created.id}`)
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
                    { label: clientMessages.createTitle },
                ]}
            />

            <header className="vehicle-heading">
                <h1>{clientMessages.createTitle}</h1>
            </header>

            {banner ? (
                <p className="form-banner" role="alert">
                    {banner}
                </p>
            ) : null}

            <section className="panel">
                <ClientForm
                    cancelTo="/clients"
                    initialValues={emptyClientFormValues}
                    onSubmit={handleSubmit}
                    serverErrors={serverErrors}
                    submitLabel={clientMessages.form.submitCreate}
                    submitting={submitting}
                />
            </section>
        </div>
    )
}

export default ClientCreatePage