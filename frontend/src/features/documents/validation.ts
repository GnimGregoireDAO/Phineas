import { acceptedContentTypes, maxFileSizeBytes } from './constants'
import { documentMessages } from './messages'

export function preflightFile(file: File): string | null {
  if (!acceptedContentTypes.includes(file.type)) {
    return documentMessages.unsupported
  }
  if (file.size === 0) {
    return documentMessages.emptyFile
  }
  if (file.size > maxFileSizeBytes) {
    return documentMessages.tooLarge
  }

  return null
}