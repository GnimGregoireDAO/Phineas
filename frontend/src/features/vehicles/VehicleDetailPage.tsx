import { Link, useParams } from 'react-router-dom'
import StatusBadge from '../dashboard/components/StatusBadge'
import { ApiError } from '../../shared/api/ApiError'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import { getVehicle } from './api'
import { messages } from './messages'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'

function VehicleDetailPage() {
  const { vehicleId = '' } = useParams()
  const client = useApiClient()
  const resource = useApiResource(
    (signal) => getVehicle(client, vehicleId, signal),
    [client, vehicleId],
  )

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

  return (
    <div className="vehicle-page">
      <nav aria-label="Fil d’Ariane" className="breadcrumb">
        <Link to="/dashboard">{messages.breadcrumbHome}</Link>
        <span aria-hidden="true">›</span>
        <Link to="/vehicles">{messages.breadcrumbInventory}</Link>
        <span aria-hidden="true">›</span>
        <span aria-current="page">
          {vehicle.year} {vehicle.make} {vehicle.model}
        </span>
      </nav>

      <header className="vehicle-heading">
        <h1>
          {vehicle.make} {vehicle.model}
        </h1>
        <StatusBadge status={vehicle.status} />
      </header>

      <section className="panel vehicle-detail" aria-label={`${vehicle.make} ${vehicle.model}`}>
        <dl className="vehicle-fields">
          <div>
            <dt>{messages.fieldYear}</dt>
            <dd>{vehicle.year}</dd>
          </div>
          <div>
            <dt>{messages.fieldMileage}</dt>
            <dd>
              {vehicle.mileage.toLocaleString('fr-CA')} {messages.mileageUnit}
            </dd>
          </div>
          <div>
            <dt>{messages.fieldColor}</dt>
            <dd>{vehicle.color ?? '—'}</dd>
          </div>
          <div>
            <dt>{messages.fieldVin}</dt>
            <dd>{vehicle.vin ?? '—'}</dd>
          </div>
          <div>
            <dt>{messages.fieldStock}</dt>
            <dd>{vehicle.qrCode}</dd>
          </div>
        </dl>

        <div className="vehicle-description">
          <h2>{messages.fieldDescription}</h2>
          <p>{vehicle.description ?? '—'}</p>
        </div>
      </section>

      <p className="vehicle-back">
        <Link to="/vehicles">{messages.backToInventory}</Link>
      </p>
    </div>
  )
}

export default VehicleDetailPage
