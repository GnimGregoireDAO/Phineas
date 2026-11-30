import { Elements, PaymentElement, useElements, useStripe } from '@stripe/react-stripe-js'
import { loadStripe, type Stripe } from '@stripe/stripe-js'
import { useMemo, useState, type FormEvent } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { useApiClient } from '../../../shared/api/useApiClient'
import { startPayment } from '../api'
import { formatMoney } from '../format'
import { transactionMessages } from '../messages'
import type { PaymentSession } from '../types'

interface PaymentPanelProps {
  transactionId: string
  amount: number
  onRefresh: () => void
}

type Phase = 'idle' | 'starting' | 'ready' | 'unavailable' | 'submitted'

function CheckoutForm({ amount, onSubmitted }: { amount: number; onSubmitted: () => void }) {
  const m = transactionMessages.payment
  const stripe = useStripe()
  const elements = useElements()
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string>()

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!stripe || !elements) {
      return
    }

    setSubmitting(true)
    setError(undefined)

    const result = await stripe.confirmPayment({
      elements,
      redirect: 'if_required',
      confirmParams: { return_url: window.location.href },
    })

    setSubmitting(false)

    if (result.error) {
      setError(result.error.message ?? m.error)
      return
    }

    onSubmitted()
  }

  return (
    <form className="vehicle-form" onSubmit={handleSubmit}>
      <PaymentElement />
      {error ? (
        <p className="form-banner" role="alert">
          {error}
        </p>
      ) : null}
      <div className="form-actions">
        <button disabled={!stripe || submitting} type="submit">
          {submitting ? m.processing : m.submit(formatMoney(amount))}
        </button>
      </div>
    </form>
  )
}

function PaymentPanel({ transactionId, amount, onRefresh }: PaymentPanelProps) {
  const m = transactionMessages.payment
  const api = useApiClient()
  const [phase, setPhase] = useState<Phase>('idle')
  const [session, setSession] = useState<PaymentSession>()
  const [error, setError] = useState<string>()
  const stripePromise = useMemo<Promise<Stripe | null> | null>(
    () => (session ? loadStripe(session.publishableKey) : null),
    [session],
  )

  async function start() {
    setPhase('starting')
    setError(undefined)

    try {
      setSession(await startPayment(api, transactionId))
      setPhase('ready')
    } catch (caught) {
      if (caught instanceof ApiError && caught.status === 503) {
        setPhase('unavailable')
        return
      }

      setError(caught instanceof ApiError ? caught.detail : m.error)
      setPhase('idle')
    }
  }

  return (
    <section aria-labelledby="transaction-payment-title" className="panel transaction-panel">
      <h2 id="transaction-payment-title">{m.title}</h2>
      <p className="field-hint">{m.secure}</p>

      {error ? (
        <p className="form-banner" role="alert">
          {error}
        </p>
      ) : null}

      {phase === 'idle' || phase === 'starting' ? (
        <div className="form-actions">
          <button disabled={phase === 'starting'} onClick={start} type="button">
            {phase === 'starting' ? m.starting : m.start}
          </button>
        </div>
      ) : null}

      {phase === 'unavailable' ? <p role="status">{m.unavailable}</p> : null}

      {phase === 'ready' && session && stripePromise ? (
        <Elements options={{ clientSecret: session.clientSecret, locale: 'fr-CA' }} stripe={stripePromise}>
          <CheckoutForm amount={amount} onSubmitted={() => setPhase('submitted')} />
        </Elements>
      ) : null}

      {phase === 'submitted' ? (
        <div role="status">
          <p>{m.submitted}</p>
          <button onClick={onRefresh} type="button">
            {m.refresh}
          </button>
        </div>
      ) : null}
    </section>
  )
}

export default PaymentPanel