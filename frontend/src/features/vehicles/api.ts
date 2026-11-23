import type { ApiClient } from '../../shared/api/useApiClient'
import type { PagedResult, Vehicle, VehicleSearchParams } from './types'

export function searchVehicles(
  client: ApiClient,
  params: VehicleSearchParams,
  signal?: AbortSignal,
): Promise<PagedResult<Vehicle>> {
  const query = new URLSearchParams()

  if (params.search?.trim()) {
    query.set('search', params.search.trim())
  }
  if (params.status) {
    query.set('status', params.status)
  }
  if (params.sortBy) {
    query.set('sortBy', params.sortBy)
  }
  if (params.descending) {
    query.set('descending', 'true')
  }

  query.set('page', String(params.page ?? 1))
  query.set('pageSize', String(params.pageSize ?? 20))

  return client.get<PagedResult<Vehicle>>(`/vehicles?${query.toString()}`, { signal })
}

export function getVehicle(
  client: ApiClient,
  vehicleId: string,
  signal?: AbortSignal,
): Promise<Vehicle> {
  return client.get<Vehicle>(`/vehicles/${vehicleId}`, { signal })
}
