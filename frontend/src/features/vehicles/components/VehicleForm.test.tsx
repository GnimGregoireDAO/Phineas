import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import VehicleForm from './VehicleForm'
import type { VehicleInput } from '../api'
import { emptyVehicleFormValues, type VehicleFormValues } from '../vehicleSchema'

interface RenderOptions {
  initialValues?: VehicleFormValues
  serverErrors?: Record<string, string>
  submitting?: boolean
}

function renderForm(options: RenderOptions = {}) {
  const onSubmit = vi.fn()

  render(
    <MemoryRouter>
      <VehicleForm
        initialValues={options.initialValues ?? emptyVehicleFormValues}
        onSubmit={onSubmit}
        serverErrors={options.serverErrors}
        submitting={options.submitting ?? false}
        submitLabel="Enregistrer"
      />
    </MemoryRouter>,
  )

  return { onSubmit }
}

async function fillValid(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('Marque'), 'Honda')
  await user.type(screen.getByLabelText('Modèle'), 'Civic')
  await user.type(screen.getByLabelText('Année'), '2022')
  await user.type(screen.getByLabelText('Kilométrage'), '38450')
  await user.type(screen.getByLabelText('VIN'), 'hgcd5f7k0mr123456')
}

describe('VehicleForm', () => {
  it('blocks the submit and shows one message per invalid field', async () => {
    const user = userEvent.setup()
    const { onSubmit } = renderForm()

    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(screen.getByText('Le champ Marque est obligatoire.')).toBeInTheDocument()
    expect(screen.getByText('Le champ Modèle est obligatoire.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits normalised values', async () => {
    const user = userEvent.setup()
    const { onSubmit } = renderForm()

    await fillValid(user)
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    const input = onSubmit.mock.calls[0][0] as VehicleInput
    expect(input.make).toBe('Honda')
    expect(input.vin).toBe('HGCD5F7K0MR123456')
    expect(input.year).toBe(2022)
    expect(input.mileage).toBe(38450)
  })

  it('shows a server error and keeps the typed values', async () => {
    const user = userEvent.setup()
    renderForm({
      initialValues: { ...emptyVehicleFormValues, make: 'Honda' },
      serverErrors: { make: 'Ce NIV existe déjà.' },
    })

    expect(screen.getByText('Ce NIV existe déjà.')).toBeInTheDocument()
    expect(screen.getByLabelText('Marque')).toHaveValue('Honda')
    expect(screen.getByLabelText('Marque')).toHaveAttribute('aria-invalid', 'true')

    // The server message stays visible until the next submit, values are preserved.
    await user.type(screen.getByLabelText('Marque'), ' Accord')
    expect(screen.getByLabelText('Marque')).toHaveValue('Honda Accord')
    expect(screen.getByText('Ce NIV existe déjà.')).toBeInTheDocument()
  })

  it('disables the submit button while saving', () => {
    renderForm({ submitting: true })

    expect(screen.getByRole('button', { name: 'Enregistrement…' })).toBeDisabled()
  })
})
