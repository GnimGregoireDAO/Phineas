import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import type {
  ApiResourceState,
} from '../../shared/api/useApiResource'

import { messagingMessages } from './messages'

export function useMessagingResource<T>(
  load: (signal: AbortSignal) => Promise<T>,
) {
  const [resource, setResource] = useState<{
    source: typeof load
    state: ApiResourceState<T>
  }>(() => ({
    source: load,
    state: { status: 'loading' },
  }))

  const [isRefreshing, setIsRefreshing] =
    useState(false)

  const refreshRef = useRef<(() => void) | null>(null)

  const reload = useCallback(() => {
    refreshRef.current?.()
  }, [])

  useEffect(() => {
    const controller = new AbortController()

    let running = false
    let pending = false

    async function refresh() {
      if (controller.signal.aborted) {
        return
      }

      if (running) {
        pending = true
        return
      }

      running = true

      setIsRefreshing(true)

      try {
        do {
          pending = false

          try {
            const data = await load(
              controller.signal,
            )

            if (controller.signal.aborted) {
              return
            }

            setResource({
              source: load,
              state: {
                status: 'ready',
                data,
              },
            })
          } catch (error: unknown) {
            if (controller.signal.aborted) {
              return
            }

            setResource({
              source: load,
              state: {
                status: 'error',
                error:
                  error instanceof Error
                    ? error
                    : new Error(
                        messagingMessages.unexpected,
                      ),
              },
            })
          }
        } while (
          pending
          && !controller.signal.aborted
        )
      } finally {
        running = false

        if (!controller.signal.aborted) {
          setIsRefreshing(false)
        }
      }
    }

    refreshRef.current = () => {
      void refresh()
    }

    void refresh()

    return () => {
      refreshRef.current = null
      controller.abort()
    }
  }, [load])

  const state: ApiResourceState<T> =
    resource.source === load
      ? resource.state
      : { status: 'loading' }

  return {
    ...state,
    isRefreshing:
      resource.source !== load || isRefreshing,
    reload,
    retry: reload,
  }
}
