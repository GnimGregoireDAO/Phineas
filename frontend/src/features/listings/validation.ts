import { listingMessages } from './messages'

export const listingLimits = {
  titleMaxLength: 200,
  descriptionMaxLength: 5000,
  toneMaxLength: 50,
} as const

export function validateListingText(title: string, description: string): Record<string, string> {
  const errors: Record<string, string> = {}

  if (title.trim().length > listingLimits.titleMaxLength) {
    errors.title = listingMessages.titleTooLong
  }
  if (description.trim().length > listingLimits.descriptionMaxLength) {
    errors.description = listingMessages.descriptionTooLong
  }

  return errors
}

export function canSaveListing(title: string, description: string): boolean {
  return title.trim().length > 0
    && description.trim().length > 0
    && Object.keys(validateListingText(title, description)).length === 0
}