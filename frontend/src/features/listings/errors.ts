import { ApiError } from '../../shared/api/ApiError'
import { listingMessages } from './messages'

export function describeGenerationError(error: unknown): string {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 429:
        return listingMessages.tooManyRequests
      case 502:
      case 503:
        return listingMessages.unavailable
      case 404:
        return listingMessages.vehicleGone
      case 403:
        return listingMessages.denied
      default:
        return error.detail
    }
  }

  return listingMessages.unexpected
}

export function describeSaveError(error: unknown): string {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 404:
        return listingMessages.vehicleGone
      case 403:
        return listingMessages.denied
      default:
        return error.detail
    }
  }

  return listingMessages.unexpected
}