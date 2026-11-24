export type ListingLanguage = 'fr' | 'en' | 'es'

export interface ListingDraft {
  vehicleId: string
  title: string
  description: string
  language: ListingLanguage
  requiresHumanReview: boolean
}

export interface Announcement {
  id: string
  vehicleId: string
  createdByUserId: string
  title: string
  description: string
  status: 'Draft' | 'Published' | 'Archived'
  createdAt: string
  updatedAt: string
  publishedAt: string | null
}

export interface GenerateListingInput {
  vehicleId: string
  language: ListingLanguage
  tone?: string
}

export interface AnnouncementDraftInput {
  vehicleId: string
  title: string
  description: string
}