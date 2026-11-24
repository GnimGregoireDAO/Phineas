import { useEffect, useRef } from 'react'
import { messages } from '../messages'

interface VehicleDeleteDialogProps {
  label: string
  deleting: boolean
  error?: string
  onCancel: () => void
  onConfirm: () => void
}

// Native <dialog> so Escape and the backdrop close the confirmation.
function VehicleDeleteDialog({
  label,
  deleting,
  error,
  onCancel,
  onConfirm,
}: VehicleDeleteDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    dialogRef.current?.showModal?.()
  }, [])

  return (
    <dialog
      aria-labelledby="vehicle-delete-title"
      className="vehicle-dialog"
      onClose={onCancel}
      open
      ref={dialogRef}
    >
      <h2 id="vehicle-delete-title">{messages.deleteTitle}</h2>
      <p>{messages.deleteMessage(label)}</p>
      {error ? (
        <p className="field-error" role="alert">
          {error}
        </p>
      ) : null}
      <div className="form-actions">
        <button disabled={deleting} onClick={onConfirm} type="button">
          {deleting ? messages.form.saving : messages.deleteConfirm}
        </button>
        <button onClick={onCancel} type="button">
          {messages.deleteCancel}
        </button>
      </div>
    </dialog>
  )
}

export default VehicleDeleteDialog
