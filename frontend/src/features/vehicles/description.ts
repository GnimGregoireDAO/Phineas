import type { ApiClient } from '../../shared/api/useApiClient'

export type DescriptionStatus = 'Original' | 'Translated' | 'Unavailable'

export interface VehicleDescription {
  vehicleId: string
  language: string
  text: string | null
  status: DescriptionStatus
}

export function getVehicleDescription(
  client: ApiClient,
  vehicleId: string,
  language: string,
  signal?: AbortSignal,
): Promise<VehicleDescription> {
  return client.get<VehicleDescription>(
    `/vehicles/${encodeURIComponent(vehicleId)}/description?language=${encodeURIComponent(language)}`,
    { signal },
  )
}