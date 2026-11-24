import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import VehicleBreadcrumbs from './components/VehicleBreadcrumbs'
import VehicleForm from './components/VehicleForm'
import { messages } from './messages'
import { toServerErrors } from './serverErrors'
import type { VehicleInput } from './api'
import { getVehicle, updateVehicle } from './api'
import type { VehicleFormValues } from './vehicleSchema'

function toFormValues(vehicle: {
  make: string
  model: string
  year: number
  mileage: number
  vin: string | null
  color: string | null
  description: string | null
}): VehicleFormValues {
  return {
    make: vehicle.make,
    model: vehicle.model,
    year: String(vehicle.year),
    mileage: String(vehicle.mileage),
    vin: vehicle.vin ?? '',
    color: vehicle.color ?? '',
    description: vehicle.description ?? '',
  }
}

function VehicleEditPage() {
  const { vehicleId = '' } = useParams()
  const client = useApiClient()
  const navigate = useNavigate()
  const resource = useApiResource(
    (signal) => getVehicle(client, vehicleId, signal),
    [client, vehicleId],
  )
  const [submitting, setSubmitting] = useState(false)
  const [serverErrors, setServerErrors] = useState<Record<string, string>>({})
  const [banner, setBanner] = useState<string>()

  if (resource.status === 'loading') {
    return <LoadingState message={messages.detailLoading} />
  }

  if (resource.status === 'error') {
    const notFound = resource.error instanceof ApiError && resource.error.status === 404

    return (
      <div className="vehicle-page">
        <ErrorState
          headingLevel="h1"
          message={notFound ? messages.notFoundMessage : resource.error.message}
          onRetry={resource.reload}
          title={notFound ? messages.notFoundTitle : messages.detailErrorTitle}
        />
        <p className="vehicle-back">
          <Link to="/vehicles">{messages.backToInventory}</Link>
        </p>
      </div>
    )
  }

  const vehicle = resource.data

  async function handleSubmit(input: VehicleInput) {
    setSubmitting(true)
    setBanner(undefined)
    setServerErrors({})

    try {
      await updateVehicle(client, vehicle.id, input)
      navigate(`/vehicles/${vehicle.id}`)
    } catch (error) {
      if (error instanceof ApiError) {
        const mapped = toServerErrors(error)

        if (Object.keys(mapped).length > 0) {
          setServerErrors(mapped)
        } else {
          setBanner(error.detail)
        }
      } else {
        setBanner(messages.bannerTitle)
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="vehicle-page">
      <VehicleBreadcrumbs
        trail={[
          { label: messages.breadcrumbInventory, to: '/vehicles' },
          { label: messages.editTitle(vehicle.make, vehicle.model) },
        ]}
      />

      <header className="vehicle-heading">
        <h1>{messages.editTitle(vehicle.make, vehicle.model)}</h1>
      </header>

      {banner ? (
        <p className="form-banner" role="alert">
          {banner}
        </p>
      ) : null}

      <section className="panel">
        <VehicleForm
          initialValues={toFormValues(vehicle)}
          onSubmit={handleSubmit}
          serverErrors={serverErrors}
          submitting={submitting}
          submitLabel={messages.form.submitEdit}
        />
      </section>
    </div>
  )
}

export default VehicleEditPage
