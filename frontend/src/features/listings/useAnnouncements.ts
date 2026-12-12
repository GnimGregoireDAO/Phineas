
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import type { PagedResult } from '../clients/types'
import { listAnnouncements } from './api'
import type { Announcement } from './types'

export const ANNOUNCEMENT_PAGE_SIZE = 20

export function useAnnouncements(vehicleId?: string, page = 1) {
  const client = useApiClient()

  const resource = useApiResource<PagedResult<Announcement>>(
    (signal) =>
      listAnnouncements(
        client,
        vehicleId,
        page,
        ANNOUNCEMENT_PAGE_SIZE,
        signal,
      ),
    [client, vehicleId, page],
  )

  return {
    state: resource,
    reload: resource.reload,
  }
}
