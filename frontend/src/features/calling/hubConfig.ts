import { apiBaseUrl } from '../../shared/api/apiConfig'

export function callsHubUrl(): string {
  return `${apiBaseUrl.replace(/\/api\/v1$/, '')}/hubs/calls`
}
