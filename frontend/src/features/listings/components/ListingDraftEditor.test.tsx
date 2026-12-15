import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import { listingMessages } from '../messages'
import ListingDraftEditor from './ListingDraftEditor'

const post = vi.fn()
const get = vi.fn()
const client = { post, get }

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const generated = {
  vehicleId: 'v1',
  title: 'Honda Civic 2022',
  description: 'Berline fiable et économique.',
  language: 'fr',
  requiresHumanReview: true,
}

const savedAnnouncement = {
  id: 'a1',
  vehicleId: 'v1',
  createdByUserId: 'u1',
  title: 'Honda Civic 2022',
  description: 'Berline fiable et économique.',
  status: 'Draft',
  createdAt: '2026-11-24T15:00:00Z',
  updatedAt: '2026-11-24T15:00:00Z',
  publishedAt: null,
}

type Responder = () => Promise<unknown>

function respond({ generate, save }: { generate?: Responder; save?: Responder } = {}) {
  post.mockImplementation((path: string) =>
    path === '/listings/generate'
      ? (generate ?? (() => Promise.resolve(generated)))()
      : (save ?? (() => Promise.resolve(savedAnnouncement)))(),
  )
}

const callsTo = (path: string) => post.mock.calls.filter(([calledPath]) => calledPath === path)

function renderEditor() {
  return render(<ListingDraftEditor vehicleId="v1" />)
}

describe('ListingDraftEditor', () => {
  afterEach(() => {
    vi.unstubAllEnvs()
  })

  beforeEach(() => {
    post.mockReset()
    get.mockReset()

  get.mockResolvedValue({
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
  })
  })

  it('explains that AI generation is unavailable without sending vehicle data', async () => {
    vi.stubEnv('VITE_AI_FEATURES_ENABLED', 'false')
    const user = userEvent.setup()
    renderEditor()

    await user.click(screen.getByRole('button', { name: listingMessages.generate }))

    expect(await screen.findByRole('dialog', { name: 'Génération d’annonces indisponible' }))
      .toBeInTheDocument()
    expect(screen.getByText(/Aucune donnée de véhicule ne sera envoyée/)).toBeInTheDocument()
    expect(callsTo('/listings/generate')).toHaveLength(0)
  })

  it('fills the editor with the generated draft', async () => {
    const user = userEvent.setup()
    respond()
    renderEditor()

    await user.click(screen.getByRole('button', { name: listingMessages.generate }))

    expect(await screen.findByDisplayValue('Honda Civic 2022')).toBeInTheDocument()
    expect(screen.getByLabelText(listingMessages.descriptionLabel)).toHaveValue(generated.description)
    expect(post).toHaveBeenCalledWith('/listings/generate', { body: { vehicleId: 'v1', language: 'fr' } })
  })

  it('blocks saving until the text is marked as reviewed', async () => {
    const user = userEvent.setup()
    respond()
    renderEditor()

    await user.click(screen.getByRole('button', { name: listingMessages.generate }))
    await screen.findByDisplayValue('Honda Civic 2022')

    const save = screen.getByRole('button', { name: listingMessages.save })
    expect(save).toBeDisabled()

    await user.click(screen.getByLabelText(listingMessages.reviewedLabel))

    expect(save).toBeEnabled()
    expect(callsTo('/announcements')).toHaveLength(0)
  })

  it('saves exactly the edited and approved text', async () => {
    const user = userEvent.setup()
    respond()
    renderEditor()

    await user.click(screen.getByRole('button', { name: listingMessages.generate }))
    const title = await screen.findByDisplayValue('Honda Civic 2022')
    await user.clear(title)
    await user.type(title, 'Honda Civic 2022 — une seule propriétaire')
    await user.click(screen.getByLabelText(listingMessages.reviewedLabel))
    await user.click(screen.getByRole('button', { name: listingMessages.save }))

    expect(await screen.findByText(listingMessages.saved)).toBeInTheDocument()
    expect(callsTo('/announcements')).toEqual([
      [
        '/announcements',
        {
          body: {
            vehicleId: 'v1',
            title: 'Honda Civic 2022 — une seule propriétaire',
            description: generated.description,
          },
        },
      ],
    ])
    expect(callsTo('/listings/generate')).toHaveLength(1)
  })

  it('keeps manual edits when the provider fails, then offers the retried suggestion without overwriting', async () => {
    const user = userEvent.setup()
    respond({ generate: () => Promise.reject(new ApiError(503, 'Unavailable.')) })
    renderEditor()

    await user.type(screen.getByLabelText(listingMessages.titleLabel), 'Mon titre')
    await user.type(screen.getByLabelText(listingMessages.descriptionLabel), 'Mon texte')
    await user.click(screen.getByRole('button', { name: listingMessages.generate }))

    expect(await screen.findByText(listingMessages.unavailable)).toBeInTheDocument()
    expect(screen.getByLabelText(listingMessages.titleLabel)).toHaveValue('Mon titre')

    respond()
    await user.click(screen.getByRole('button', { name: listingMessages.retry }))

    const replace = await screen.findByRole('button', { name: listingMessages.replace })
    expect(screen.getByLabelText(listingMessages.titleLabel)).toHaveValue('Mon titre')

    await user.click(replace)

    expect(screen.getByLabelText(listingMessages.titleLabel)).toHaveValue('Honda Civic 2022')
    expect(callsTo('/listings/generate')).toHaveLength(2)
  })

  it('lets staff write and save manually when generation is unavailable', async () => {
    const user = userEvent.setup()
    respond({ generate: () => Promise.reject(new ApiError(503, 'Unavailable.')) })
    renderEditor()

    await user.type(screen.getByLabelText(listingMessages.titleLabel), 'Toyota Corolla 2021')
    await user.type(screen.getByLabelText(listingMessages.descriptionLabel), 'Texte rédigé à la main.')
    await user.click(screen.getByLabelText(listingMessages.reviewedLabel))
    await user.click(screen.getByRole('button', { name: listingMessages.save }))

    expect(await screen.findByText(listingMessages.saved)).toBeInTheDocument()
    expect(callsTo('/listings/generate')).toHaveLength(0)
    expect(callsTo('/announcements')).toHaveLength(1)
  })

  it('shows the rate limit message on 429', async () => {
    const user = userEvent.setup()
    respond({ generate: () => Promise.reject(new ApiError(429, 'Too many.')) })
    renderEditor()

    await user.click(screen.getByRole('button', { name: listingMessages.generate }))

    expect(await screen.findByText(listingMessages.tooManyRequests)).toBeInTheDocument()
  })
  it('displays the saved announcement immediately after saving', async () => {
  const user = userEvent.setup()

  respond()

  get.mockResolvedValueOnce({
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
  })

  renderEditor()

  expect(
    await screen.findByText(listingMessages.announcementsEmpty),
  ).toBeInTheDocument()

  get.mockResolvedValue({
    items: [savedAnnouncement],
    page: 1,
    pageSize: 20,
    totalCount: 1,
  })

  await user.click(
    screen.getByRole('button', {
      name: listingMessages.generate,
    }),
  )

  await screen.findByDisplayValue(generated.title)

  await user.click(
    screen.getByLabelText(listingMessages.reviewedLabel),
  )

  await user.click(
    screen.getByRole('button', {
      name: listingMessages.save,
    }),
  )

  expect(
    await screen.findByText(listingMessages.saved),
  ).toBeInTheDocument()

  expect(
    await screen.findByRole('heading', {
      name: savedAnnouncement.title,
    }),
  ).toBeInTheDocument()

  expect(
    screen.getByText(listingMessages.statusDraft),
  ).toBeInTheDocument()

  expect(
    screen.queryByText(listingMessages.announcementsEmpty),
  ).not.toBeInTheDocument()

  expect(get).toHaveBeenCalledTimes(2)
})
})

