import { apiBaseUrl } from '../../shared/api/apiConfig'

// apiBaseUrl is `http://host:port/api/v1`; the hub lives next to the API.
export function vehicleStatusHubUrl(): string {
  return `${apiBaseUrl.replace(/\/api\/v1$/, '')}/hubs/vehicle-status`
}
