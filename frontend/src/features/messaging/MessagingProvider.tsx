import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'

import { useApiClient } from '../../shared/api/useApiClient'
import { listConversations } from './api'
import { MessagingContext } from './messagingContext'
import { useMessagingHub } from './useMessagingHub'

const PAGE_SIZE = 100
const REFRESH_DELAY_MS = 150

interface MessagingProviderProps {
  children: ReactNode
}

export function MessagingProvider({
  children,
}: MessagingProviderProps) {


  const client = useApiClient()

  const [unreadCount, setUnreadCount] =
    useState<number | null>(null)

  const [revision, setRevision] = useState(0)

  const [messageRevision, setMessageRevision] =
    useState(0)

  const refreshTimer = useRef<
    ReturnType<typeof setTimeout> | null
  >(null)

  const pendingMessageRefresh = useRef(false)

  const scheduleRefresh = useCallback(
    (includeMessages: boolean) => {
      if (includeMessages) {
        pendingMessageRefresh.current = true
      }

      if (refreshTimer.current !== null) {
        return
      }

      refreshTimer.current = setTimeout(() => {
        refreshTimer.current = null

        setRevision((current) => current + 1)

        if (pendingMessageRefresh.current) {
          pendingMessageRefresh.current = false

          setMessageRevision(
            (current) => current + 1,
          )
        }
      }, REFRESH_DELAY_MS)
    },
    [],
  )

  const refresh = useCallback(() => {
    scheduleRefresh(false)
  }, [scheduleRefresh])

  const synchronize = useCallback(() => {
    scheduleRefresh(true)
  }, [scheduleRefresh])

  useEffect(() => {
    return () => {
      if (refreshTimer.current !== null) {
        clearTimeout(refreshTimer.current)
        refreshTimer.current = null
      }

      pendingMessageRefresh.current = false
    }
  }, [])

  const { connectionState, reconnect } = useMessagingHub({
    onMessageReceived: synchronize,
    onConversationCreated: refresh,
    onReadStateUpdated: refresh,
    onConnected: synchronize,
    onReconnected: synchronize,
  })

  useEffect(() => {
    const controller = new AbortController()

    async function loadUnreadCount() {
      try {
        const conversations = new Map<string, number>()

        let page = 1
        let totalCount = 0

        do {
          const result = await listConversations(
            client,
            {
              page,
              pageSize: PAGE_SIZE,
            },
            controller.signal,
          )

          if (controller.signal.aborted) {
            return
          }

          for (const conversation of result.items) {
            conversations.set(
              conversation.id,
              conversation.unreadCount,
            )
          }

          totalCount = result.totalCount
          page += 1

          if (result.items.length === 0) {
            break
          }
        } while ((page - 1) * PAGE_SIZE < totalCount)

        const count = Array.from(
          conversations.values(),
        ).reduce(
          (total, unread) => total + unread,
          0,
        )

        if (!controller.signal.aborted) {
          setUnreadCount(count)
        }
      } catch {
        if (!controller.signal.aborted) {
          setUnreadCount(null)
        }
      }
    }

    void loadUnreadCount()

    return () => controller.abort()
  }, [client, revision])

  const value = useMemo(
    () => ({
      connectionState,
      unreadCount,
      revision,
      messageRevision,
      reconnect,
      refresh,
    }),
    [
      connectionState,
      unreadCount,
      revision,
      messageRevision,
      reconnect,
      refresh,
    ],
  )

  return (
    <MessagingContext.Provider value={value}>
      {children}
    </MessagingContext.Provider>
  )
}