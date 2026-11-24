import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import VehicleBreadcrumbs from './components/VehicleBreadcrumbs'
import VehicleForm from './components/VehicleForm'
import { messages } from './messages'
import { emptyVehicleFormValues } from './vehicleSchema'
import { createVehicle, type VehicleInput } from './api'
import { toServerErrors } from './serverErrors'

function VehicleCreatePage() {
  const client = useApiClient()
  const navigate = useNavigate()
  const [submitting, setSubmitting] = useState(false)
  const [serverErrors, setServerErrors] = useState<Record<string, string>>({})
  const [banner, setBanner] = useState<string>()

  async function handleSubmit(input: VehicleInput) {
    setSubmitting(true)
    setBanner(undefined)
    setServerErrors({})

    try {
      const vehicle = await createVehicle(client, input)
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
          { label: messages.createTitle },
        ]}
      />

      <header className="vehicle-heading">
        <h1>{messages.createTitle}</h1>
      </header>

      {banner ? (
        <p className="form-banner" role="alert">
          {banner}
        </p>
      ) : null}

      <section className="panel">
        <VehicleForm
          initialValues={emptyVehicleFormValues}
          onSubmit={handleSubmit}
          serverErrors={serverErrors}
          submitting={submitting}
          submitLabel={messages.form.submitCreate}
        />
      </section>
    </div>
  )
}

export default VehicleCreatePage
