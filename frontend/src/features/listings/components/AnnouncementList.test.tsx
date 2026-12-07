
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import { listingMessages } from '../messages'
import type { Announcement } from '../types'
import AnnouncementList from './AnnouncementList'

const get = vi.fn()
const client = { get }

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const announcement: Announcement = {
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

function respond(
  items: Announcement[] = [],
  page = 1,
  totalCount = items.length,
) {
  get.mockResolvedValue({
    items,
    page,
    pageSize: 20,
    totalCount,
  })
}

function renderList(vehicleId = 'v1') {
  return render(
    <AnnouncementList
      vehicleId={vehicleId}
      refreshVersion={0}
    />,
  )
}

describe('AnnouncementList', () => {
  beforeEach(() => {
    get.mockReset()
    respond()
  })

  it('displays saved announcements', async () => {
    respond([announcement])
    renderList()

    expect(
      await screen.findByRole('heading', {
        name: announcement.title,
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByText(announcement.description),
    ).toBeInTheDocument()

    expect(
      screen.getByText(listingMessages.statusDraft),
    ).toBeInTheDocument()
  })

  it('shows an empty message when no announcements exist', async () => {
    renderList()

    expect(
      await screen.findByText(
        listingMessages.announcementsEmpty,
      ),
    ).toBeInTheDocument()
  })

  it('shows a loading message while fetching announcements', () => {
    get.mockImplementation(
      () => new Promise(() => {}),
    )

    renderList()

    expect(
      screen.getByText(
        listingMessages.announcementsLoading,
      ),
    ).toBeInTheDocument()
  })

  it('shows an error when fetching announcements fails', async () => {
    get.mockRejectedValue(
      new ApiError(500, 'Internal server error.'),
    )

    renderList()

    expect(
      await screen.findByRole('alert'),
    ).toHaveTextContent(
      listingMessages.announcementsError,
    )
  })

  it('retries fetching announcements after an error', async () => {
    const user = userEvent.setup()

    get.mockRejectedValueOnce(
      new ApiError(500, 'Internal server error.'),
    )

    renderList()

    const retry = await screen.findByRole('button', {
      name: listingMessages.retry,
    })

    respond([announcement])

    await user.click(retry)

    expect(
      await screen.findByRole('heading', {
        name: announcement.title,
      }),
    ).toBeInTheDocument()

    expect(get).toHaveBeenCalledTimes(2)
  })

  it('requests announcements for the selected vehicle', async () => {
    renderList('v2')

    await screen.findByText(
      listingMessages.announcementsEmpty,
    )

    expect(get).toHaveBeenCalledWith(
      '/announcements?vehicleId=v2&page=1&pageSize=20',
      { signal: expect.any(AbortSignal) },
    )
  })

  it('navigates between announcement pages', async () => {
    const user = userEvent.setup()

    const secondAnnouncement: Announcement = {
      ...announcement,
      id: 'a2',
      title: 'Deuxième annonce Honda Civic',
    }

    respond([announcement], 1, 21)

    renderList()

    await screen.findByRole('heading', {
      name: announcement.title,
    })

    expect(
      screen.getByRole('button', {
        name: listingMessages.previousPage,
      }),
    ).toBeDisabled()

    respond([secondAnnouncement], 2, 21)

    await user.click(
      screen.getByRole('button', {
        name: listingMessages.nextPage,
      }),
    )

    expect(
      await screen.findByRole('heading', {
        name: secondAnnouncement.title,
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByText(listingMessages.pageLabel(2)),
    ).toBeInTheDocument()

    expect(get).toHaveBeenLastCalledWith(
      '/announcements?vehicleId=v1&page=2&pageSize=20',
      { signal: expect.any(AbortSignal) },
    )

    expect(
      screen.getByRole('button', {
        name: listingMessages.nextPage,
      }),
    ).toBeDisabled()

    respond([announcement], 1, 21)

    await user.click(
      screen.getByRole('button', {
        name: listingMessages.previousPage,
      }),
    )

    expect(
      await screen.findByRole('heading', {
        name: announcement.title,
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByText(listingMessages.pageLabel(1)),
    ).toBeInTheDocument()
  })

  it('lists announcements across all vehicles when no vehicle is selected', async () => {
    respond([announcement])
    render(<AnnouncementList refreshVersion={0} />)

    expect(await screen.findByRole('heading', { name: announcement.title })).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith(
      '/announcements?page=1&pageSize=20',
      { signal: expect.any(AbortSignal) },
    )
  })

  it('shows the global empty message when there are no announcements', async () => {
    render(<AnnouncementList refreshVersion={0} />)

    expect(await screen.findByText(listingMessages.allAnnouncementsEmpty)).toBeInTheDocument()
  })
})
