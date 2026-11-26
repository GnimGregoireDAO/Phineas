import type { ApiClient } from '../../shared/api/useApiClient'
import type { PagedResult, Vehicle, VehicleSearchParams, VehicleStatus } from './types'

export interface VehicleInput {
  make: string
  model: string
  year: number
  mileage: number
  vin?: string | null
  color?: string | null
  description?: string | null
}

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

export function createVehicle(
  client: ApiClient,
  input: VehicleInput,
): Promise<Vehicle> {
  return client.post<Vehicle>('/vehicles', { body: input })
}

export function updateVehicle(
  client: ApiClient,
  vehicleId: string,
  input: VehicleInput,
): Promise<Vehicle> {
  return client.put<Vehicle>(`/vehicles/${vehicleId}`, { body: input })
}

export function deleteVehicle(
  client: ApiClient,
  vehicleId: string,
  signal?: AbortSignal,
): Promise<void> {
  return client.del<void>(`/vehicles/${vehicleId}`, { signal })
}

// The QR code encodes the vehicle's stock token: only that token travels around.
export function resolveVehicleByQr(
  client: ApiClient,
  code: string,
  signal?: AbortSignal,
): Promise<Vehicle> {
  return client.get<Vehicle>(`/vehicles/by-qr/${encodeURIComponent(code)}`, { signal })
}

export interface ChangeVehicleStatusInput {
  status: VehicleStatus
  note?: string
}

export function changeVehicleStatus(
  client: ApiClient,
  vehicleId: string,
  input: ChangeVehicleStatusInput,
): Promise<Vehicle> {
  return client.post<Vehicle>(`/vehicles/${vehicleId}/status`, { body: input })
}
