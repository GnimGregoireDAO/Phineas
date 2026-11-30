import { currentLocale } from '../../../i18n'
import { useState, type FormEvent } from 'react'
import StatusBadge from '../../dashboard/components/StatusBadge'
import { statusLabels } from '../../dashboard/messages'
import { ApiError } from '../../../shared/api/ApiError'
import { useApiClient } from '../../../shared/api/useApiClient'
import { changeVehicleStatus } from '../api'
import { messages } from '../messages'
import type { Vehicle, VehicleStatus } from '../types'
import { statusTargetsForRoles } from './statusTargets'

interface ScanResultProps {
  vehicle: Vehicle
  roles: readonly string[]
  onChanged: (vehicle: Vehicle) => void
  onScanAnother: () => void
}

export default function ScanResult({
  vehicle,
  roles,
  onChanged,
  onScanAnother,
}: ScanResultProps) {
  const client = useApiClient()
  const targets = statusTargetsForRoles(roles)
  const [selected, setSelected] = useState<VehicleStatus>(vehicle.status)
  const [note, setNote] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string>()
  const [confirmation, setConfirmation] = useState<string>()

  const canChangeStatus = targets.length > 0

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (selected === vehicle.status) {
      return
    }

    const trimmedNote = note.trim()

    setSubmitting(true)
    setError(undefined)
    setConfirmation(undefined)

    try {
      const updated = await changeVehicleStatus(client, vehicle.id, {
        status: selected,
        note: trimmedNote ? trimmedNote : undefined,
      })

      onChanged(updated)
      setConfirmation(messages.statusUpdated)
    } catch (cause) {
      // A rejection (403 forbidden, 409 impossible transition) keeps the vehicle
      // visible and simply explains why nothing changed.
      setError(cause instanceof ApiError ? cause.detail : messages.unexpectedError)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <section className="panel qr-result" aria-labelledby="qr-result-title">
      <div className="qr-result-heading">
        <h2 id="qr-result-title">{messages.scanResultTitle}</h2>
        <StatusBadge status={vehicle.status} />
      </div>

      <p className="qr-result-vehicle">
        {vehicle.year} {vehicle.make} {vehicle.model}
      </p>

      <dl className="vehicle-fields">
        <div>
          <dt>{messages.fieldVin}</dt>
          <dd>{vehicle.vin ?? '—'}</dd>
        </div>
        <div>
          <dt>{messages.fieldMileage}</dt>
          <dd>
            {vehicle.mileage.toLocaleString(currentLocale())} {messages.mileageUnit}
          </dd>
        </div>
        <div>
          <dt>{messages.fieldStock}</dt>
          <dd>{vehicle.qrCode}</dd>
        </div>
      </dl>

      {canChangeStatus ? (
        <form className="qr-status-form" onSubmit={handleSubmit}>
          <h3>{messages.statusChangeTitle}</h3>
          <p className="field-hint">{messages.statusChangeHint}</p>

          <div className="form-field">
            <label htmlFor="status-target">{messages.fieldStatus}</label>
            <select
              id="status-target"
              onChange={(event) => setSelected(event.target.value as VehicleStatus)}
              value={selected}
            >
              {targets.map((target) => (
                <option key={target} value={target}>
                  {statusLabels[target]}
                </option>
              ))}
            </select>
          </div>

          <div className="form-field">
            <label htmlFor="status-note">{messages.noteLabel}</label>
            <input
              id="status-note"
              onChange={(event) => setNote(event.target.value)}
              placeholder={messages.notePlaceholder}
              value={note}
            />
          </div>

          {error ? (
            <p className="form-banner" role="alert">
              {error}
            </p>
          ) : null}

          {confirmation ? (
            <p className="qr-confirmation" role="status">
              {confirmation}
            </p>
          ) : null}

          <div className="form-actions">
            <button disabled={submitting || selected === vehicle.status} type="submit">
              {submitting ? messages.updatingStatus : messages.updateStatus}
            </button>
            <button className="qr-scan-again" onClick={onScanAnother} type="button">
              {messages.scanAnother}
            </button>
          </div>
        </form>
      ) : null}
    </section>
  )
}
