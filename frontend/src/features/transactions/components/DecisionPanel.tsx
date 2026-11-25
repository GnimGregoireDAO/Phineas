import { useState } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { useApiClient } from '../../../shared/api/useApiClient'
import { approveTransaction, rejectTransaction } from '../api'
import { transactionMessages } from '../messages'
import { transactionLimits } from '../transactionSchema'
import type { Transaction } from '../types'

interface DecisionPanelProps {
  transactionId: string
  onDecided: (transaction: Transaction) => void
}

type Action = 'approve' | 'reject'

function DecisionPanel({ transactionId, onDecided }: DecisionPanelProps) {
  const api = useApiClient()
  const m = transactionMessages.decision
  const [busy, setBusy] = useState<Action | null>(null)
  const [reason, setReason] = useState('')
  const [reasonError, setReasonError] = useState<string>()
  const [error, setError] = useState<string>()

  async function run(action: Action) {
    const trimmed = reason.trim()

    if (action === 'reject') {
      if (!trimmed) {
        setReasonError(m.reasonRequired)
        return
      }

      if (trimmed.length > transactionLimits.maxRejectionReasonLength) {
        setReasonError(m.reasonTooLong)
        return
      }
    }

    setBusy(action)
    setError(undefined)
    setReasonError(undefined)

    try {
      const updated =
        action === 'approve'
          ? await approveTransaction(api, transactionId)
          : await rejectTransaction(api, transactionId, trimmed)
      onDecided(updated)
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.detail : m.error)
    } finally {
      setBusy(null)
    }
  }

  return (
    <section aria-labelledby="transaction-decision-title" className="panel transaction-panel">
      <h2 id="transaction-decision-title">{m.title}</h2>

      {error ? (
        <p className="form-banner" role="alert">
          {error}
        </p>
      ) : null}

      <p className="field-hint">{m.approveHint}</p>

      <div className="form-field">
        <label htmlFor="transaction-reject-reason">{m.reasonLabel}</label>
        <textarea
          aria-describedby={reasonError ? 'transaction-reject-reason-error' : undefined}
          aria-invalid={reasonError ? true : undefined}
          id="transaction-reject-reason"
          maxLength={transactionLimits.maxRejectionReasonLength}
          onChange={(event) => {
            setReason(event.target.value)
            setReasonError(undefined)
          }}
          rows={3}
          value={reason}
        />
        {reasonError ? (
          <p className="field-error" id="transaction-reject-reason-error">
            {reasonError}
          </p>
        ) : null}
      </div>

      <div className="transaction-decision-actions">
        <button disabled={busy !== null} onClick={() => run('approve')} type="button">
          {busy === 'approve' ? m.approving : m.approve}
        </button>
        <button className="transaction-reject" disabled={busy !== null} onClick={() => run('reject')} type="button">
          {busy === 'reject' ? m.rejecting : m.reject}
        </button>
      </div>
    </section>
  )
}

export default DecisionPanel