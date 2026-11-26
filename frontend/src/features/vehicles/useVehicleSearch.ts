import { useCallback, useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import { searchVehicles } from './api'
import { statusLabels } from './messages'
import type { PagedResult, Vehicle, VehicleSearchParams, VehicleStatus } from './types'

const DEBOUNCE_MS = 300
export const INVENTORY_PAGE_SIZE = 20

export function useVehicleSearch() {
  const client = useApiClient()
  const [searchParams, setSearchParams] = useSearchParams()

  const statusParam = searchParams.get('status')
  const status = statusParam && statusParam in statusLabels
    ? (statusParam as VehicleStatus)
    : undefined
  const sortBy = searchParams.get('sortBy') ?? 'make'
  const descending = searchParams.get('descending') === 'true'
  const page = Number.parseInt(searchParams.get('page') ?? '1', 10)

  const [draftSearch, setDraftSearch] = useState(searchParams.get('search') ?? '')

  const updateParams = useCallback(
    (patch: Record<string, string | undefined>) => {
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)

          for (const [key, value] of Object.entries(patch)) {
            if (value === undefined || value === '') {
              next.delete(key)
            } else {
              next.set(key, value)
            }
          }

          return next
        },
        { replace: true },
      )
    },
    [setSearchParams],
  )

  // The free-text search is debounced so typing does not fire one request per key press.
  useEffect(() => {
    if (draftSearch === (searchParams.get('search') ?? '')) {
      return
    }

    const timer = window.setTimeout(() => {
      const nextPage = draftSearch ? undefined : '1'
      updateParams({ search: draftSearch, page: nextPage })
    }, DEBOUNCE_MS)

    return () => window.clearTimeout(timer)
  }, [draftSearch, searchParams, updateParams])

  const params = useMemo<VehicleSearchParams>(
    () => ({
      search: searchParams.get('search') ?? undefined,
      status,
      sortBy,
      descending,
      page,
      pageSize: INVENTORY_PAGE_SIZE,
    }),
    [descending, page, sortBy, searchParams, status],
  )

  const resource = useApiResource<PagedResult<Vehicle>>(
    (signal) => searchVehicles(client, params, signal),
    [client, params],
  )

  const totalPages =
    resource.status === 'ready'
      ? Math.max(1, Math.ceil(resource.data.totalCount / INVENTORY_PAGE_SIZE))
      : 1

  return {
    state: resource,
    reload: resource.reload,
    totalPages,
    filters: {
      searchInput: draftSearch,
      status,
      sortBy,
      descending,
      onSearchChange: setDraftSearch,
      onStatusChange: (next: VehicleStatus | undefined) =>
        updateParams({ status: next, page: '1' }),
      onSortByChange: (next: string) => updateParams({ sortBy: next, page: '1' }),
      onDescendingChange: (next: boolean) =>
        updateParams({ descending: next ? 'true' : undefined, page: '1' }),
      onPageChange: (next: number) => updateParams({ page: String(next) }),
    },
  }
}
