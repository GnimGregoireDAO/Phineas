import type { VehicleStatus } from '../types'

const AllTargets: VehicleStatus[] = [
  'InInspection',
  'Cleaning',
  'Available',
  'Reserved',
  'Sold',
]

// Mirrors Phineas.Domain/Rules/VehicleStatusRules.CanRoleSetStatus: mechanics stay
// inside preparation statuses. The API still rejects anything it disallows.
const PreparationTargets: VehicleStatus[] = ['InInspection', 'Cleaning', 'Available']

export function statusTargetsForRoles(roles: readonly string[]): VehicleStatus[] {
  if (roles.includes('Director') || roles.includes('SalesAdvisor')) {
    return AllTargets
  }

  return roles.includes('MechanicPreparer') ? PreparationTargets : []
}
