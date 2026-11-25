import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import ClientBreadcrumbs from '../clients/components/ClientBreadcrumbs'
import { createTransaction, loadSaleOptions } from './api'
import { transactionMessages as m } from './messages'
import { toTransactionServerErrors } from './serverErrors'
import {
  emptyTransactionFormValues,
  toTransactionInput,
  validateTransactionInput,
  type TransactionFormValues,
} from './transactionSchema'
import type { TransactionKind } from './types'
import './transactions.css'

type TextField = Exclude<keyof TransactionFormValues, 'kind'>

const kinds: TransactionKind[] = ['Direct', 'Financing']

function TransactionCreatePage() {
  const api = useApiClient()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const options = useApiResource((signal) => loadSaleOptions(api, signal), [api])
  const [values, setValues] = useState(() =>
    emptyTransactionFormValues({
      clientId: searchParams.get('clientId') ?? undefined,
      vehicleId: searchParams.get('vehicleId') ?? undefined,
    }),
  )
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [submitting, setSubmitting] = useState(false)
  const [banner, setBanner] = useState<string>()

  function update(field: TextField, value: string) {
    setValues((current) => ({ ...current, [field]: value }))
    setErrors((current) => {
      const next = { ...current }
      delete next[field]
      return next
    })
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const validationErrors = validateTransactionInput(values)
    setErrors(validationErrors)

    if (Object.keys(validationErrors).length > 0) {
      return
    }

    setSubmitting(true)
    setBanner(undefined)

    try {
      const created = await createTransaction(api, toTransactionInput(values))
      navigate(`/transactions/${created.id}`)
    } catch (error) {
      if (error instanceof ApiError) {
        const mapped = toTransactionServerErrors(error)

        if (Object.keys(mapped).length > 0) {
          setErrors(mapped)
        } else {
          setBanner(error.detail || m.bannerTitle)
        }
      } else {
        setBanner(m.bannerTitle)
      }
    } finally {
      setSubmitting(false)
    }
  }

  const fieldProps = (field: TextField) => ({
    id: `transaction-${field}`,
    value: values[field],
    'aria-invalid': errors[field] ? true : undefined,
    'aria-describedby': errors[field] ? `transaction-${field}-error` : undefined,
  })

  const fieldError = (field: TextField) =>
    errors[field] ? (
      <p className="field-error" id={`transaction-${field}-error`}>
        {errors[field]}
      </p>
    ) : null

  const textInput = (field: TextField, label: string) => (
    <div className="form-field">
      <label htmlFor={`transaction-${field}`}>{label}</label>
      <input
        autoComplete="off"
        inputMode={field === 'lender' ? undefined : 'decimal'}
        onChange={(event) => update(field, event.target.value)}
        type="text"
        {...fieldProps(field)}
      />
      {fieldError(field)}
    </div>
  )

  return (
    <div className="vehicle-page">
      <ClientBreadcrumbs
        trail={[{ label: m.breadcrumbTransactions, to: '/transactions' }, { label: m.createTitle }]}
      />

      <header className="vehicle-heading">
        <h1>{m.createTitle}</h1>
      </header>

      {banner ? (
        <p className="form-banner" role="alert">
          {banner}
        </p>
      ) : null}

      {options.status === 'loading' ? <LoadingState message={m.form.optionsLoading} /> : null}

      {options.status === 'error' ? (
        <ErrorState
          headingLevel="h2"
          message={options.error.message}
          onRetry={options.reload}
          title={m.form.optionsError}
        />
      ) : null}

      {options.status === 'ready' ? (
        <section className="panel">
          <form className="vehicle-form" noValidate onSubmit={handleSubmit}>
            <div className="form-field">
              <label htmlFor="transaction-clientId">{m.form.client}</label>
              <select onChange={(event) => update('clientId', event.target.value)} {...fieldProps('clientId')}>
                <option value="">{m.form.choose}</option>
                {options.data.clients.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} · {item.email}
                  </option>
                ))}
              </select>
              {fieldError('clientId')}
            </div>

            <div className="form-field">
              <label htmlFor="transaction-vehicleId">{m.form.vehicle}</label>
              <select onChange={(event) => update('vehicleId', event.target.value)} {...fieldProps('vehicleId')}>
                <option value="">{m.form.choose}</option>
                {options.data.vehicles.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.year} {item.make} {item.model} — {m.vehicleStatus[item.status] ?? item.status}
                  </option>
                ))}
              </select>
              {errors.vehicleId ? fieldError('vehicleId') : <p className="field-hint">{m.form.vehicleHint}</p>}
            </div>

            <fieldset className="transaction-kind">
              <legend>{m.form.kind}</legend>
              {kinds.map((kind) => (
                <label htmlFor={`transaction-kind-${kind}`} key={kind}>
                  <input
                    checked={values.kind === kind}
                    id={`transaction-kind-${kind}`}
                    name="transaction-kind"
                    onChange={() => setValues((current) => ({ ...current, kind }))}
                    type="radio"
                    value={kind}
                  />
                  {m.kind[kind]}
                </label>
              ))}
            </fieldset>

            {textInput('amount', m.form.amount)}

            {values.kind === 'Financing' ? (
              <fieldset className="transaction-financing">
                <legend>{m.form.financingLegend}</legend>
                {textInput('downPayment', m.form.downPayment)}
                {textInput('termMonths', m.form.termMonths)}
                {textInput('interestRate', m.form.interestRate)}
                {textInput('lender', m.form.lender)}
              </fieldset>
            ) : null}

            <div className="form-actions">
              <button disabled={submitting} type="submit">
                {submitting ? m.form.saving : m.form.submit}
              </button>
              <Link className="vehicle-cancel" to="/transactions">
                {m.form.cancel}
              </Link>
            </div>
          </form>
        </section>
      ) : null}
    </div>
  )
}

export default TransactionCreatePage