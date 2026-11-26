import { Link, useParams } from 'react-router-dom'
import { QRCodeSVG } from 'qrcode.react'
import { ApiError } from '../../../shared/api/ApiError'
import ErrorState from '../../../shared/ui/ErrorState'
import LoadingState from '../../../shared/ui/LoadingState'
import { useApiClient } from '../../../shared/api/useApiClient'
import { useApiResource } from '../../../shared/api/useApiResource'
import VehicleBreadcrumbs from '../components/VehicleBreadcrumbs'
import { getVehicle } from '../api'
import { messages } from '../messages'

function QrLabelPage() {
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
    <div className="vehicle-page qr-label-page">
      <VehicleBreadcrumbs
        trail={[
          { label: messages.breadcrumbInventory, to: '/vehicles' },
          {
            label: `${vehicle.year} ${vehicle.make} ${vehicle.model}`,
            to: `/vehicles/${vehicle.id}`,
          },
          { label: messages.qrLabelTitle },
        ]}
      />

      <header className="vehicle-heading">
        <h1>{messages.qrLabelTitle}</h1>
        <div className="vehicle-heading-actions">
          <button className="qr-print" onClick={() => window.print()} type="button">
            {messages.qrPrint}
          </button>
        </div>
      </header>

      {/* Only this block survives printing: no navigation, no VIN, no owner data. */}
      <section
        className="panel qr-label-area"
        aria-label={`${messages.qrLabelTitle} — ${vehicle.make} ${vehicle.model}`}
      >
        <QRCodeSVG includeMargin size={220} value={vehicle.qrCode} />
        <p className="qr-label-caption">
          {vehicle.year} {vehicle.make} {vehicle.model}
        </p>
        <p className="qr-label-code">
          {messages.qrCodeLabel} : {vehicle.qrCode}
        </p>
        <p className="field-hint qr-hint">{messages.qrHint}</p>
      </section>

      <p className="vehicle-back">
        <Link to={`/vehicles/${vehicle.id}`}>{messages.backToVehicle}</Link>
      </p>
    </div>
  )
}

export default QrLabelPage
