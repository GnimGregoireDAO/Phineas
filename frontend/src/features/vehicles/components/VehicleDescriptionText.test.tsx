import { act, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import i18n from '../../../i18n'
import { createFakeApiClient, problem } from '../../../test/utils'
import VehicleDescriptionText from './VehicleDescriptionText'

const client = createFakeApiClient()

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const original = 'Véhicule propre, un seul propriétaire.'

describe('VehicleDescriptionText', () => {
  beforeEach(() => {
    client.get.mockReset()
  })

  it('shows the translation returned for the interface language', async () => {
    client.get.mockResolvedValue({ vehicleId: 'v1', language: 'fr', text: original, status: 'Translated' })

    render(<VehicleDescriptionText original={original} vehicleId="v1" />)

    expect(await screen.findByText(original)).toBeInTheDocument()
    expect(client.get).toHaveBeenCalledWith('/vehicles/v1/description?language=fr', expect.anything())
  })

  it('reloads the description when the user switches language', async () => {
    client.get.mockImplementation((path: string) =>
      Promise.resolve(
        path.endsWith('language=en')
          ? { vehicleId: 'v1', language: 'en', text: 'Clean vehicle, one owner.', status: 'Translated' }
          : { vehicleId: 'v1', language: 'fr', text: original, status: 'Translated' },
      ),
    )
    render(<VehicleDescriptionText original={original} vehicleId="v1" />)
    await screen.findByText(original)

    await act(async () => {
      await i18n.changeLanguage('en')
    })

    expect(await screen.findByText('Clean vehicle, one owner.')).toBeInTheDocument()
  })

  it('keeps the original text with a notice when translation is unavailable', async () => {
    client.get.mockResolvedValue({ vehicleId: 'v1', language: 'fr', text: original, status: 'Unavailable' })

    render(<VehicleDescriptionText original={original} vehicleId="v1" />)

    expect(
      await screen.findByText('Traduction automatique indisponible : texte affiché dans sa langue d’origine.'),
    ).toBeInTheDocument()
    expect(screen.getByText(original)).toBeInTheDocument()
  })

  it('keeps the original text when the request fails', async () => {
    client.get.mockRejectedValue(problem(500))

    render(<VehicleDescriptionText original={original} vehicleId="v1" />)

    await waitFor(() => expect(client.get).toHaveBeenCalled())
    expect(screen.getByText(original)).toBeInTheDocument()
  })

  it('does not call the API when the vehicle has no description', () => {
    render(<VehicleDescriptionText original={null} vehicleId="v1" />)

    expect(screen.getByText('—')).toBeInTheDocument()
    expect(client.get).not.toHaveBeenCalled()
  })
})