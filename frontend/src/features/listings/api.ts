import type { ApiClient } from '../../shared/api/useApiClient'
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