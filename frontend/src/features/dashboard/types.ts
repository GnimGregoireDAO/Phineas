export type VehicleStatus =
  | 'InInspection'
  | 'Cleaning'
  | 'Available'
  | 'Reserved'
  | 'Sold'

export interface StatusCount {
  status: VehicleStatus
  count: number
}

export interface RecentStatusChange {
  vehicleId: string
  vehicleLabel: string
  previousStatus: VehicleStatus
  newStatus: VehicleStatus
  changedAt: string
  changedByName: string
}

export interface DashboardSummary {
  vehiclesByStatus: StatusCount[]
  totalVehicles: number
  recentStatusChanges: RecentStatusChange[]
}
