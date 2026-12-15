import { useEffect, useRef } from 'react'
import {
  featureAvailabilityMessages,
  type UnavailableAiFeature,
} from '../../features/ai/featureAvailabilityMessages'

interface FeatureUnavailableDialogProps {
  feature: UnavailableAiFeature
  onClose: () => void
}

export function FeatureUnavailableDialog({
  feature,
  onClose,
}: FeatureUnavailableDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const message = featureAvailabilityMessages[feature]

  useEffect(() => {
    const dialog = dialogRef.current
    if (dialog && !dialog.open) {
      dialog.showModal?.()
      if (!dialog.open) {
        dialog.setAttribute('open', '')
      }
    }

    return () => {
      if (dialog?.open) {
        if (typeof dialog.close === 'function') {
          dialog.close()
        } else {
          dialog.removeAttribute('open')
        }
      }
    }
  }, [])

  return (
    <dialog
      aria-labelledby="feature-unavailable-title"
      className="feature-unavailable-dialog"
      onCancel={(event) => {
        event.preventDefault()
        onClose()
      }}
      ref={dialogRef}
    >
      <span aria-hidden="true" className="feature-unavailable-mark">!</span>
      <h2 id="feature-unavailable-title">{message.title}</h2>
      <p>{message.body}</p>
      <p className="feature-unavailable-alternative">{message.alternative}</p>
      <button autoFocus onClick={onClose} type="button">
        {message.close}
      </button>
    </dialog>
  )
}
