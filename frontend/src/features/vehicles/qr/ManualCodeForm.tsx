import { useState, type FormEvent } from 'react'
import { messages } from '../messages'

interface ManualCodeFormProps {
  loading: boolean
  onSubmit: (code: string) => void
}

// Always available: a denied or missing camera must never block the lookup.
export default function ManualCodeForm({ loading, onSubmit }: ManualCodeFormProps) {
  const [code, setCode] = useState('')

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    const trimmed = code.trim()
    if (!trimmed) {
      return
    }

    onSubmit(trimmed)
  }

  return (
    <form className="qr-manual" onSubmit={handleSubmit}>
      <h2 className="panel-caption">{messages.scanManualTitle}</h2>
      <div className="form-field">
        <label htmlFor="manual-code">{messages.scanManualLabel}</label>
        <input
          id="manual-code"
          onChange={(event) => setCode(event.target.value)}
          value={code}
        />
      </div>
      <div className="form-actions">
        <button disabled={loading || !code.trim()} type="submit">
          {messages.scanManualSubmit}
        </button>
      </div>
    </form>
  )
}
