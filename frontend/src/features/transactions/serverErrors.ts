import { ApiError } from '../../shared/api/ApiError'

export function toTransactionServerErrors(error: ApiError): Record<string, string> {
  const mapped: Record<string, string> = {}

  for (const [field, details] of Object.entries(error.errors ?? {})) {
    if (details.length === 0) {
      continue
    }

    const key = field.split('.').pop() ?? field
    mapped[key.charAt(0).toLowerCase() + key.slice(1)] = details[0]
  }

  return mapped
}