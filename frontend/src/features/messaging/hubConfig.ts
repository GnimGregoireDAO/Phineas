import { apiBaseUrl } from '../../shared/api/apiConfig'

export function messagingHubUrl(): string {
  return `${apiBaseUrl.replace(/\/api\/v1$/, '')}/hubs/messaging`
}
