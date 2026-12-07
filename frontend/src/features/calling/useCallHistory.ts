import { useEffect, useState } from 'react'
import { useApiClient } from '../../shared/api/useApiClient'
import { listCallHistory } from './api'
import { useCalling } from './callingContext'
import type { CallHistoryResponse } from './types'

const pageSize = 20

export function useCallHistory(conversationId: string) {
  const client = useApiClient()
  const calling = useCalling()
  const enabled = calling !== null
  const revision = calling?.historyRevision
  const [pageCount, setPageCount] = useState(1)
  const [state, setState] = useState<{
    calls: CallHistoryResponse[]; hasOlder: boolean; error: boolean
  }>({ calls: [], hasOlder: false, error: false })

  useEffect(() => {
    if (!enabled) {
      return
    }

    const controller = new AbortController()
    void Promise.all(Array.from({ length: pageCount }, (_, index) => listCallHistory(
      client, conversationId, { page: index + 1, pageSize }, controller.signal,
    ))).then((pages) => {
      if (!controller.signal.aborted) {
        const entries = new Map(pages.flatMap((page) => page.items.map((entry) => [entry.id, entry] as const)))
        setState({ calls: [...entries.values()], hasOlder: pageCount * pageSize < pages[0].totalCount, error: false })
      }
    }).catch(() => {
      if (!controller.signal.aborted) {
        setState((previous) => ({ ...previous, error: true }))
      }
    })
    return () => controller.abort()
  }, [client, conversationId, enabled, pageCount, revision])

  return { ...state, loadOlder: () => setPageCount((count) => count + 1) }
}
