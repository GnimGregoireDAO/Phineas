import type { ApiClient } from '../../shared/api/useApiClient'
import type { PagedResult } from '../clients/types'
import type { Announcement, AnnouncementDraftInput, GenerateListingInput, ListingDraft } from './types'


export function generateListing(client: ApiClient, input: GenerateListingInput): Promise<ListingDraft> {
  return client.post<ListingDraft>('/listings/generate', {
    body: {
      vehicleId: input.vehicleId,
      language: input.language,
      tone: input.tone?.trim() || undefined,
    },
  })
}

export function saveAnnouncementDraft(client: ApiClient, input: AnnouncementDraftInput): Promise<Announcement> {
  return client.post<Announcement>('/announcements', { body: input })
}
export function listAnnouncements(
  client: ApiClient,
  vehicleId?: string,
  page = 1,
  pageSize = 20,
  signal?: AbortSignal,
): Promise<PagedResult<Announcement>> {
  const query = new URLSearchParams()

  if (vehicleId) {
    query.set('vehicleId', vehicleId)
  }
  query.set('page', String(page))
  query.set('pageSize', String(pageSize))

  return client.get<PagedResult<Announcement>>(
    `/announcements?${query.toString()}`,
    { signal },
  )
}