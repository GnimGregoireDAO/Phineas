import { useState } from 'react'
import ErrorState from '../../../shared/ui/ErrorState'
import LoadingState from '../../../shared/ui/LoadingState'
import { ApiError } from '../../../shared/api/ApiError'
import { useApiClient } from '../../../shared/api/useApiClient'
import { useCurrentProfile } from '../../auth/currentProfile'
import type { IScannerError } from '@yudiel/react-qr-scanner'
import { resolveVehicleByQr } from '../api'
import { messages } from '../messages'
import type { Vehicle } from '../types'
import ManualCodeForm from './ManualCodeForm'
import QrScanner from './QrScanner'
import ScanResult from './ScanResult'

type Lookup =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'found'; vehicle: Vehicle }
  | { status: 'unknown' }
  | { status: 'denied'; message: string }

export default function QrScanPage() {
  const client = useApiClient()
  const { state } = useCurrentProfile()
  const roles = state.status === 'ready' ? state.profile.roles : []

  const [lookup, setLookup] = useState<Lookup>({ status: 'idle' })
  const [cameraOn, setCameraOn] = useState(false)
  const [cameraError, setCameraError] = useState<string>()

  // getUserMedia refuses to run on a plain HTTP origin; say so before the tap.
  const secureContext = window.isSecureContext

  const lookupCode = async (code: string) => {
    setLookup({ status: 'loading' })

    try {
      const vehicle = await resolveVehicleByQr(client, code)

      // Unmounting the scanner stops the camera stream; no torch stays on.
      setCameraOn(false)
      setCameraError(undefined)
      setLookup({ status: 'found', vehicle })
    } catch (cause) {
      setCameraOn(false)

      if (cause instanceof ApiError && cause.status === 404) {
        setLookup({ status: 'unknown' })
      } else if (cause instanceof ApiError && (cause.status === 401 || cause.status === 403)) {
        setLookup({ status: 'denied', message: cause.detail })
      } else {
        const detail = cause instanceof ApiError ? cause.detail : undefined
        setLookup({ status: 'denied', message: detail ?? messages.scanLookupError })
      }
    }
  }

  const handleCameraError = (error: IScannerError) => {
    setCameraOn(false)
    setCameraError(messages.cameraErrorLabels[error.kind] ?? error.message)
  }

  const retry = () => {
    setLookup({ status: 'idle' })
    setCameraError(undefined)
  }

  return (
    <div className="vehicle-page qr-page">
      <header className="vehicle-heading">
        <div>
          <h1>{messages.scanTitle}</h1>
          <p className="field-hint">{messages.scanSubtitle}</p>
        </div>
      </header>

      {lookup.status === 'found' ? (
        <ScanResult
          key={lookup.vehicle.id}
          onChanged={(vehicle) => setLookup({ status: 'found', vehicle })}
          onScanAnother={() => {
            setCameraOn(false)
            retry()
          }}
          roles={roles}
          vehicle={lookup.vehicle}
        />
      ) : null}

      {lookup.status !== 'found' ? (
        <section className="panel qr-scan" aria-labelledby="qr-scan-title">
          <h2 className="visually-hidden" id="qr-scan-title">
            {messages.scanCameraTitle}
          </h2>

          {cameraError ? (
            <div className="qr-camera-error" role="alert">
              <h3>{messages.scanDeniedTitle}</h3>
              <p>
                {cameraError} {messages.scanDeniedMessage}
              </p>
            </div>
          ) : null}

          {!secureContext ? (
            <p className="field-hint">{messages.scanCameraHint}</p>
          ) : null}

          {cameraOn ? (
            <div className="qr-camera">
              <QrScanner onError={handleCameraError} onScan={lookupCode} />
              <button
                className="qr-close-camera"
                onClick={() => setCameraOn(false)}
                type="button"
              >
                {messages.scanCloseCamera}
              </button>
            </div>
          ) : (
            <button
              className="qr-activate"
              disabled={!secureContext}
              onClick={() => {
                setCameraError(undefined)
                setCameraOn(true)
              }}
              type="button"
            >
              {messages.scanActivateCamera}
            </button>
          )}

          {lookup.status === 'loading' ? (
            <LoadingState message={messages.scanLoading} />
          ) : null}

          {lookup.status === 'unknown' ? (
            <div className="qr-unknown" role="alert">
              <h3>{messages.scanUnknownTitle}</h3>
              <p>{messages.scanUnknownMessage}</p>
              <button className="qr-retry" onClick={retry} type="button">
                {messages.scanRetry}
              </button>
            </div>
          ) : null}

          {lookup.status === 'denied' ? (
            <ErrorState
              headingLevel="h2"
              message={lookup.message}
              onRetry={retry}
              title={messages.scanAccessDeniedTitle}
            />
          ) : null}

          <ManualCodeForm loading={lookup.status === 'loading'} onSubmit={lookupCode} />
        </section>
      ) : null}
    </div>
  )
}
