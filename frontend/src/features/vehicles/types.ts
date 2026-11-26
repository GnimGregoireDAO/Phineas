export type VehicleStatus =
  | 'InInspection'
  | 'Cleaning'
  | 'Available'
  | 'Reserved'
  | 'Sold'

export interface Vehicle {
  id: string
  make: string
  model: string
  year: number
  mileage: number
  vin: string | null
  color: string | null
  description: string | null
  status: VehicleStatus
  qrCode: string
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface VehicleSearchParams {
  search?: string
  status?: VehicleStatus
  sortBy?: string
  descending?: boolean
  page?: number
  pageSize?: number
}
