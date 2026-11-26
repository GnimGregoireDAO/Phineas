import { ApiError } from '../../shared/api/ApiError'
import { documentMessages } from './messages'

export function describeDocumentError(error: unknown): string {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 400:
        return documentMessages.unsupported
      case 403:
        return documentMessages.denied
      case 413:
        return documentMessages.tooLarge
      case 503:
        return documentMessages.storageUnavailable
      default:
        return error.detail
    }
  }

  return documentMessages.unexpected
}