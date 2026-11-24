import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'
import { searchClients } from './api'
import type { ClientSummary, PagedResult } from './types'

const DEBOUNCE_MS = 300
export const CLIENT_PAGE_SIZE = 20

export function useClientSearch() {
    const client = useApiClient()
    const [searchParams, setSearchParams] = useSearchParams()
    const search = searchParams.get('search') ?? ''
    const parsedPage = Number.parseInt(searchParams.get('page') ?? '1', 10)
    const page = Number.isInteger(parsedPage) && parsedPage > 0 ? parsedPage : 1
    const [draftSearch, setDraftSearch] = useState(search)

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

    useEffect(() => {
        if (draftSearch.trim() === search) {
            return
        }

        const timer = window.setTimeout(() => {
            updateParams({ search: draftSearch.trim(), page: undefined })
        }, DEBOUNCE_MS)

        return () => window.clearTimeout(timer)
    }, [draftSearch, search, updateParams])

    const resource = useApiResource<PagedResult<ClientSummary>>(
        (signal) =>
            searchClients(client, { search: search || undefined, page, pageSize: CLIENT_PAGE_SIZE }, signal),
        [client, search, page],
    )

    return {
        state: resource,
        reload: resource.reload,
        searchInput: draftSearch,
        onSearchChange: setDraftSearch,
        onPageChange: (next: number) => updateParams({ page: next > 1 ? String(next) : undefined }),
    }
}