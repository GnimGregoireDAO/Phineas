import { ApiError } from '../../shared/api/ApiError'
import { messages } from './messages'

// Maps Problem Details field errors (camelCase) to form fields.
export function toServerErrors(error: ApiError): Record<string, string> {
  const mapped: Record<string, string> = {}

  for (const [field, details] of Object.entries(error.errors ?? {})) {
    if (!details.length) {
      continue
    }

    mapped[field] =
      field === 'vin' && error.status === 409 ? messages.vinTaken : details[0]
  }

  return mapped
}
