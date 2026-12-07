import { apiBaseUrl } from '../../shared/api/apiConfig'

export function callingHubUrl(): string {
  return `${apiBaseUrl.replace(/\/api\/v1$/, '')}/hubs/calling`
}