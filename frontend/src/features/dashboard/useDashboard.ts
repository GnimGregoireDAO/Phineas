import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import { getDashboardSummary } from './api'

export function useDashboard() {
  const client = useApiClient()

  return useApiResource((signal) => getDashboardSummary(client, signal), [client])
}
