import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { VehicleInput } from '../api'
import { messages } from '../messages'
import {
  toVehicleInput,
  validateVehicleInput,
  type VehicleFormValues,
} from '../vehicleSchema'

interface VehicleFormProps {
  initialValues: VehicleFormValues
  submitLabel: string
  submitting: boolean
  serverErrors?: Record<string, string>
  onSubmit: (input: VehicleInput) => void
}

function VehicleForm({
  initialValues,
  submitLabel,
  submitting,
  serverErrors = {},
  onSubmit,
}: VehicleFormProps) {
  const [values, setValues] = useState(initialValues)
  const [errors, setErrors] = useState<Record<string, string>>({})

  function update(field: keyof VehicleFormValues, value: string) {
    setValues((current) => ({ ...current, [field]: value }))
    setErrors((current) => {
      const next = { ...current }
      delete next[field]
      return next
    })
  }

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const validationErrors = validateVehicleInput(values)
    setErrors(validationErrors)

    if (Object.keys(validationErrors).length > 0) {
      return
    }

    onSubmit(toVehicleInput(values))
  }

  const errorFor = (field: keyof VehicleFormValues) =>
    errors[field] ?? serverErrors[field]

  const fieldProps = (field: keyof VehicleFormValues) => {
    const error = errorFor(field)

    return {
      'aria-invalid': error ? true : undefined,
      'aria-describedby': error ? `${field}-error` : undefined,
    }
  }

  return (
    <form className="vehicle-form" onSubmit={handleSubmit}>
      <div className="form-field">
        <label htmlFor="make">{messages.form.make}</label>
        <input
          id="make"
          onChange={(event) => update('make', event.target.value)}
          type="text"
          value={values.make}
          {...fieldProps('make')}
        />
        {errorFor('make') ? (
          <p className="field-error" id="make-error">
            {errorFor('make')}
          </p>
        ) : null}
      </div>

      <div className="form-field">
        <label htmlFor="model">{messages.form.model}</label>
        <input
          id="model"
          onChange={(event) => update('model', event.target.value)}
          type="text"
          value={values.model}
          {...fieldProps('model')}
        />
        {errorFor('model') ? (
          <p className="field-error" id="model-error">
            {errorFor('model')}
          </p>
        ) : null}
      </div>

      <div className="form-grid">
        <div className="form-field">
          <label htmlFor="year">{messages.form.year}</label>
          <input
            id="year"
            inputMode="numeric"
            onChange={(event) => update('year', event.target.value)}
            type="text"
            value={values.year}
            {...fieldProps('year')}
          />
          {errorFor('year') ? (
            <p className="field-error" id="year-error">
              {errorFor('year')}
            </p>
          ) : null}
        </div>

        <div className="form-field">
          <label htmlFor="mileage">{messages.form.mileage}</label>
          <input
            id="mileage"
            inputMode="numeric"
            onChange={(event) => update('mileage', event.target.value)}
            type="text"
            value={values.mileage}
            {...fieldProps('mileage')}
          />
          {errorFor('mileage') ? (
            <p className="field-error" id="mileage-error">
              {errorFor('mileage')}
            </p>
          ) : null}
        </div>
      </div>

      <div className="form-field">
        <label htmlFor="vin">{messages.form.vin}</label>
        <input
          id="vin"
          onChange={(event) => update('vin', event.target.value)}
          type="text"
          value={values.vin}
          {...fieldProps('vin')}
        />
        {errorFor('vin') ? (
          <p className="field-error" id="vin-error">
            {errorFor('vin')}
          </p>
        ) : (
          <p className="field-hint" id="vin-hint">
            {messages.form.vinHint}
          </p>
        )}
      </div>

      <div className="form-field">
        <label htmlFor="color">{messages.form.color}</label>
        <input
          id="color"
          onChange={(event) => update('color', event.target.value)}
          type="text"
          value={values.color}
          {...fieldProps('color')}
        />
        {errorFor('color') ? (
          <p className="field-error" id="color-error">
            {errorFor('color')}
          </p>
        ) : null}
      </div>

      <div className="form-field">
        <label htmlFor="description">{messages.form.description}</label>
        <textarea
          id="description"
          onChange={(event) => update('description', event.target.value)}
          rows={5}
          value={values.description}
          {...fieldProps('description')}
        />
        {errorFor('description') ? (
          <p className="field-error" id="description-error">
            {errorFor('description')}
          </p>
        ) : null}
      </div>

      <div className="form-actions">
        <button disabled={submitting} type="submit">
          {submitting ? messages.form.saving : submitLabel}
        </button>
        <Link className="vehicle-cancel" to="/vehicles">
          {messages.form.cancel}
        </Link>
      </div>
    </form>
  )
}

export default VehicleForm
