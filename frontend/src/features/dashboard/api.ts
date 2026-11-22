import type { ApiClient } from '../../shared/api/useApiClient'
import type { DashboardSummary } from './types'

export function getDashboardSummary(
  client: ApiClient,
  signal?: AbortSignal,
): Promise<DashboardSummary> {
  return client.get<DashboardSummary>('/dashboard', { signal })
}
