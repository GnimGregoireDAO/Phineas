import { ApiError } from '../../shared/api/ApiError'
import { clientMessages } from './messages'

export function toClientServerErrors(error: ApiError): Record<string, string> {
    if (error.status === 409) {
        return { email: clientMessages.emailTaken }
    }

    const mapped: Record<string, string> = {}

    for (const [field, details] of Object.entries(error.errors ?? {})) {
        if (details.length > 0) {
            mapped[field] = details[0]
        }
    }

    return mapped
}