import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import AssistantPage from './AssistantPage'

const api = vi.hoisted(() => ({ post: vi.fn() }))

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => api,
}))

class RecognitionFixture extends EventTarget {
  processLocally = false
  lang = ''
  interimResults = false
  continuous = false
  onresult: ((event: Event & { results: ArrayLike<ArrayLike<{ transcript: string }>> }) => void) | null = null
  onerror: ((event: Event) => void) | null = null
  onend: (() => void) | null = null
  start = vi.fn()
  stop = vi.fn(() => this.onend?.())
  abort = vi.fn(() => this.onend?.())
}

describe('AssistantPage', () => {
  beforeEach(() => {
    api.post.mockReset()
    Object.defineProperty(window, 'speechSynthesis', {
      configurable: true,
      value: undefined,
    })
  })

  afterEach(() => {
    vi.unstubAllEnvs()
  })

  it('explains that the production AI service is unavailable without sending a request', async () => {
    vi.stubEnv('VITE_AI_FEATURES_ENABLED', 'false')
    render(<MemoryRouter><AssistantPage /></MemoryRouter>)

    expect(await screen.findByRole('dialog', { name: 'Assistant inventaire indisponible' }))
      .toBeInTheDocument()
    expect(api.post).not.toHaveBeenCalled()
    expect(screen.getByText(/Aucune question ne sera envoyée/)).toBeInTheDocument()

    await userEvent.setup().click(
      screen.getByRole('button', { name: 'Ouvrir l’inventaire' }),
    )
    expect(api.post).not.toHaveBeenCalled()
  })

  it('requires local recognition and transcript review before submitting', async () => {
    const instances: RecognitionFixture[] = []
    class LocalRecognitionFixture extends RecognitionFixture {
      constructor() {
        super()
        instances.push(this)
      }
    }
    Object.defineProperty(window, 'SpeechRecognition', {
      configurable: true,
      value: LocalRecognitionFixture,
    })
    api.post.mockResolvedValue({
      correlationId: 'correlation-1',
      outcome: 'Search',
      message: 'Aucun véhicule correspondant n’a été trouvé.',
      vehicles: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
    })

    render(<MemoryRouter><AssistantPage /></MemoryRouter>)
    expect(screen.getByText(/Aucun audio n’est téléversé/)).toBeInTheDocument()
    const user = userEvent.setup()
    await user.click(screen.getByRole('button', { name: 'Commencer la dictée locale' }))

    expect(instances[0]?.processLocally).toBe(true)
    expect(api.post).not.toHaveBeenCalled()
    act(() => {
      instances[0]?.onresult?.({
        results: [[{ transcript: 'Honda rouge' }]],
      } as unknown as Event & { results: ArrayLike<ArrayLike<{ transcript: string }>> })
    })
    expect(screen.getByLabelText('Votre question')).toHaveValue('Honda rouge')

    await user.click(screen.getByRole('button', { name: 'Arrêter et réviser' }))
    expect(api.post).not.toHaveBeenCalled()
    await user.click(screen.getByRole('button', { name: 'Rechercher' }))
    await waitFor(() => expect(api.post).toHaveBeenCalledWith(
      '/assistant/search',
      { body: { question: 'Honda rouge', page: 1, pageSize: 20 } },
    ))
  })

  it('keeps the text answer and disables playback when no local voice exists', async () => {
    api.post.mockResolvedValue({
      correlationId: 'correlation-2',
      outcome: 'Search',
      message: 'Aucun véhicule correspondant n’a été trouvé.',
      vehicles: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
    })

    render(<MemoryRouter><AssistantPage /></MemoryRouter>)
    const user = userEvent.setup()
    await user.type(screen.getByLabelText('Votre question'), 'Honda rouge')
    await user.click(screen.getByRole('button', { name: 'Rechercher' }))

    expect(await screen.findByText('Aucun véhicule correspondant n’a été trouvé.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Écouter la réponse' })).toBeDisabled()
    expect(screen.getByText('Aucune voix locale n’est disponible. La réponse reste affichée en texte.')).toBeInTheDocument()
  })

  it('lets the user pause, resume, and stop local speech playback', async () => {
    const voice: SpeechSynthesisVoice = {
      default: false,
      lang: 'fr-CA',
      localService: true,
      name: 'Local French',
      voiceURI: 'local-fr',
    }
    const synthesis = {
      addEventListener: vi.fn(),
      cancel: vi.fn(),
      getVoices: vi.fn(() => [voice]),
      pause: vi.fn(),
      removeEventListener: vi.fn(),
      resume: vi.fn(),
      speak: vi.fn(),
    }
    class UtteranceFixture {
      voice: SpeechSynthesisVoice | null = null
      onend: (() => void) | null = null
      onerror: (() => void) | null = null
      readonly text: string

      constructor(text: string) {
        this.text = text
      }
    }
    Object.defineProperty(window, 'speechSynthesis', {
      configurable: true,
      value: synthesis,
    })
    vi.stubGlobal('SpeechSynthesisUtterance', UtteranceFixture)
    api.post.mockResolvedValue({
      correlationId: 'correlation-3',
      outcome: 'Search',
      message: 'Deux véhicules correspondants.',
      vehicles: [],
      page: 1,
      pageSize: 20,
      totalCount: 2,
    })

    render(<MemoryRouter><AssistantPage /></MemoryRouter>)
    const user = userEvent.setup()
    await user.type(screen.getByLabelText('Votre question'), 'Honda rouge')
    await user.click(screen.getByRole('button', { name: 'Rechercher' }))
    await screen.findByText('Deux véhicules correspondants.')
    await user.click(screen.getByRole('button', { name: 'Écouter la réponse' }))
    await user.click(screen.getByRole('button', { name: 'Mettre en pause' }))

    expect(synthesis.pause).toHaveBeenCalledOnce()
    await user.click(screen.getByRole('button', { name: 'Reprendre la lecture' }))
    expect(synthesis.resume).toHaveBeenCalledOnce()
    await user.click(screen.getByRole('button', { name: 'Arrêter la lecture' }))
    expect(synthesis.cancel).toHaveBeenCalled()
    expect(screen.getByRole('button', { name: 'Écouter la réponse' })).toBeInTheDocument()
  })

  it('paginates results and sorts through the same validated search request', async () => {
    const vehicles = [{
      id: 'vehicle-1',
      make: 'Honda',
      model: 'Civic',
      year: 2020,
      color: 'Red',
      mileage: 12000,
      status: 'Available',
    }]
    const response = (page: number, descending = false) => ({
      correlationId: `correlation-${page}`,
      outcome: 'Search',
      message: 'Matching vehicles.',
      vehicles,
      page,
      pageSize: 20,
      totalCount: 21,
      sortBy: 'year',
      descending,
    })
    api.post
      .mockResolvedValueOnce(response(1))
      .mockResolvedValueOnce(response(2))
      .mockResolvedValueOnce(response(1, true))

    render(<MemoryRouter><AssistantPage /></MemoryRouter>)
    const user = userEvent.setup()
    await user.type(screen.getByLabelText('Votre question'), 'Honda rouge')
    await user.click(screen.getByRole('button', { name: 'Rechercher' }))
    await screen.findByText('Matching vehicles.')
    await user.click(screen.getByRole('button', { name: 'Suivant' }))

    await waitFor(() => expect(api.post).toHaveBeenNthCalledWith(
      2,
      '/assistant/search',
      { body: { question: 'Honda rouge', page: 2, pageSize: 20, sortBy: 'year', descending: false } },
    ))
    await user.click(screen.getByRole('button', { name: 'Année' }))
    await waitFor(() => expect(api.post).toHaveBeenNthCalledWith(
      3,
      '/assistant/search',
      { body: { question: 'Honda rouge', page: 1, pageSize: 20, sortBy: 'year', descending: true } },
    ))
  })

  it('discards a recording on cancel without submitting it', async () => {
    class LocalRecognitionFixture extends RecognitionFixture {}
    Object.defineProperty(window, 'SpeechRecognition', {
      configurable: true,
      value: LocalRecognitionFixture,
    })

    render(<MemoryRouter><AssistantPage /></MemoryRouter>)
    const user = userEvent.setup()
    await user.click(screen.getByRole('button', { name: 'Commencer la dictée locale' }))
    await user.click(screen.getByRole('button', { name: 'Annuler la dictée' }))

    expect(api.post).not.toHaveBeenCalled()
    expect(screen.getByLabelText('Votre question')).toHaveValue('')
    expect(screen.getByRole('button', { name: 'Rechercher' })).toBeDisabled()
  })
})
