import { currentLocale } from '../../i18n'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import StatusBadge from '../dashboard/components/StatusBadge'
import { ApiError } from '../../shared/api/ApiError'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import VehicleBreadcrumbs from './components/VehicleBreadcrumbs'
import VehicleDeleteDialog from './components/VehicleDeleteDialog'
import VehicleDescriptionText from './components/VehicleDescriptionText'
import DocumentPanel from '../documents/components/DocumentPanel'
import ListingDraftEditor from '../listings/components/ListingDraftEditor'
import { transactionMessages } from '../transactions/messages'
import { useCurrentProfile } from '../auth/currentProfile'
import { deleteVehicle, getVehicle } from './api'
import { messages } from './messages'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'

function VehicleDetailPage() {
  const { vehicleId = '' } = useParams()
  const client = useApiClient()
  const navigate = useNavigate()
  const { state, hasRole } = useCurrentProfile()
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const [deleting, setDeleting] = useState(false)
  const [deleteError, setDeleteError] = useState<string>()
  const resource = useApiResource(
    (signal) => getVehicle(client, vehicleId, signal),
    [client, vehicleId],
  )

  // Role checks are decorative only; the API enforces the real authorization.
  const canEdit = state.status === 'ready' && hasRole('Director', 'SalesAdvisor')
  const canDelete = state.status === 'ready' && hasRole('Director')

  async function handleConfirmedDelete() {
    if (resource.status !== 'ready') {
      return
    }

    setDeleting(true)
    setDeleteError(undefined)

    try {
      await deleteVehicle(client, resource.data.id)
      navigate('/vehicles')
    } catch (error) {
      setDeleteError(
        error instanceof ApiError ? error.detail : messages.deleteError,
      )
    } finally {
      setDeleting(false)
    }
  }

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
      <VehicleBreadcrumbs
        trail={[
          { label: messages.breadcrumbInventory, to: '/vehicles' },
          {
            label: `${vehicle.year} ${vehicle.make} ${vehicle.model}`,
          },
        ]}
      />

      <header className="vehicle-heading">
        <h1>
          {vehicle.make} {vehicle.model}
        </h1>
        <div className="vehicle-heading-actions">
          <StatusBadge status={vehicle.status} />
          {canEdit ? (
            <Link className="vehicle-edit-link" to={`/vehicles/${vehicle.id}/edit`}>
              {messages.editAction}
            </Link>
          ) : null}
          <Link className="qr-label-link" to={`/vehicles/${vehicle.id}/qr`}>
            {messages.qrLabelTitle}
          </Link>
          {canDelete ? (
            <button
              className="vehicle-delete"
              onClick={() => setConfirmingDelete(true)}
              type="button"
            >
              {messages.deleteButton}
            </button>
          ) : null}
        </div>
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
              {vehicle.mileage.toLocaleString(currentLocale())} {messages.mileageUnit}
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
          <VehicleDescriptionText original={vehicle.description} vehicleId={vehicle.id} />
        </div>
      </section>

      {canEdit && (vehicle.status === 'Available' || vehicle.status === 'Reserved') ? (
        <p className="vehicle-heading-action">
          <Link className="vehicle-create-link" to={`/transactions/new?vehicleId=${vehicle.id}`}>
            {transactionMessages.sellAction}
          </Link>
        </p>
      ) : null}

      {canEdit ? <ListingDraftEditor vehicleId={vehicle.id} /> : null}

      <DocumentPanel parentId={vehicle.id} parentType="vehicle" />

      <p className="vehicle-back">
        <Link to="/vehicles">{messages.backToInventory}</Link>
      </p>

      {confirmingDelete && resource.data ? (
        <VehicleDeleteDialog
          deleting={deleting}
          error={deleteError}
          label={`${resource.data.year} ${resource.data.make} ${resource.data.model}`}
          onCancel={() => setConfirmingDelete(false)}
          onConfirm={handleConfirmedDelete}
        />
      ) : null}
    </div>
  )
}

export default VehicleDetailPage
