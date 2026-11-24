import { useState } from 'react'
import { Link } from 'react-router-dom'
import { clientMessages } from '../messages'
import { toClientInput, validateClientInput, type ClientFormValues } from '../clientSchema'
import type { ClientInput } from '../types'

interface ClientFormProps {
    initialValues: ClientFormValues
    submitLabel: string
    submitting: boolean
    cancelTo: string
    serverErrors?: Record<string, string>
    onSubmit: (input: ClientInput) => void
}

function ClientForm({
                        initialValues,
                        submitLabel,
                        submitting,
                        cancelTo,
                        serverErrors = {},
                        onSubmit,
                    }: ClientFormProps) {
    const [values, setValues] = useState(initialValues)
    const [errors, setErrors] = useState<Record<string, string>>({})

    function update(field: keyof ClientFormValues, value: string) {
        setValues((current) => ({ ...current, [field]: value }))
        setErrors((current) => {
            const next = { ...current }
            delete next[field]
            return next
        })
    }

    function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
        event.preventDefault()

        const validationErrors = validateClientInput(values)
        setErrors(validationErrors)

        if (Object.keys(validationErrors).length > 0) {
            return
        }

        onSubmit(toClientInput(values))
    }

    const errorFor = (field: keyof ClientFormValues) => errors[field] ?? serverErrors[field]

    const fieldProps = (field: keyof ClientFormValues) => {
        const error = errorFor(field)

        return {
            id: `client-${field}`,
            value: values[field],
            'aria-invalid': error ? true : undefined,
            'aria-describedby': error ? `client-${field}-error` : undefined,
        }
    }

    const fieldError = (field: keyof ClientFormValues) =>
        errorFor(field) ? (
            <p className="field-error" id={`client-${field}-error`}>
                {errorFor(field)}
            </p>
        ) : null

    return (
        <form className="vehicle-form" noValidate onSubmit={handleSubmit}>
            <div className="form-field">
                <label htmlFor="client-name">{clientMessages.form.name}</label>
                <input
                    autoComplete="off"
                    onChange={(event) => update('name', event.target.value)}
                    type="text"
                    {...fieldProps('name')}
                />
                {fieldError('name')}
            </div>

            <div className="form-field">
                <label htmlFor="client-email">{clientMessages.form.email}</label>
                <input
                    autoComplete="off"
                    onChange={(event) => update('email', event.target.value)}
                    type="email"
                    {...fieldProps('email')}
                />
                {fieldError('email')}
            </div>

            <div className="form-field">
                <label htmlFor="client-phone">{clientMessages.form.phone}</label>
                <input
                    autoComplete="off"
                    inputMode="tel"
                    onChange={(event) => update('phone', event.target.value)}
                    type="tel"
                    {...fieldProps('phone')}
                />
                {errorFor('phone') ? (
                    fieldError('phone')
                ) : (
                    <p className="field-hint">{clientMessages.form.phoneHint}</p>
                )}
            </div>

            <div className="form-field">
                <label htmlFor="client-address">{clientMessages.form.address}</label>
                <textarea
                    onChange={(event) => update('address', event.target.value)}
                    rows={3}
                    {...fieldProps('address')}
                />
                {fieldError('address')}
            </div>

            <div className="form-actions">
                <button disabled={submitting} type="submit">
                    {submitting ? clientMessages.form.saving : submitLabel}
                </button>
                <Link className="vehicle-cancel" to={cancelTo}>
                    {clientMessages.form.cancel}
                </Link>
            </div>
        </form>
    )
}

export default ClientForm