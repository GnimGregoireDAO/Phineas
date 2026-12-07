import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import { useApiClient } from '../../shared/api/useApiClient'

import {
  listMessages,
  sendMessage as sendMessageRequest,
  markConversationAsRead,
} from './api'

import { messagingMessages } from './messages'

import {
  MAX_MESSAGE_LENGTH,
  type Message,
} from './types'

const PAGE_SIZE = 20

function mergeMessages(
  current: Message[],
  incoming: Message[],
): Message[] {
  const messages = new Map<string, Message>()

  for (const message of current) {
    messages.set(message.id, message)
  }

  for (const message of incoming) {
    messages.set(message.id, message)
  }

  return Array.from(messages.values()).sort(
    (first, second) =>
      first.sequenceNumber - second.sequenceNumber,
  )
}

interface HistoryState {
  conversationId: string | null
  messages: Message[]
  totalCount: number
  isLoading: boolean
  error: Error | null
}

function initialHistory(
  conversationId: string | null,
): HistoryState {
  return {
    conversationId,
    messages: [],
    totalCount: 0,
    isLoading: conversationId !== null,
    error: null,
  }
}

export function useMessages(
  conversationId: string | null,
) {
  const client = useApiClient()

  const [history, setHistory] = useState<HistoryState>(
    () => initialHistory(conversationId),
  )

  const [isSending, setIsSending] = useState(false)
  const [sendError, setSendError] = useState<Error | null>(null)
  const [readError, setReadError] = useState<Error | null>(null)

  const requestRef = useRef<AbortController | null>(null)
  const sendingRef = useRef(false)
  const generationRef = useRef(0)
  const loadedPagesRef = useRef(1)
  const oldestSequenceRef = useRef<number | null>(null)
  const pendingPagesRef = useRef(0)

  const loadHistory = useCallback(
    async (pages: number) => {
      if (!conversationId) {
        return
      }

      if (requestRef.current !== null) {
        pendingPagesRef.current = Math.max(
          pendingPagesRef.current,
          pages,
        )

        return
      }

      const controller = new AbortController()

      requestRef.current = controller

      setHistory((current) => ({
        ...(current.conversationId === conversationId
          ? current
          : initialHistory(conversationId)),
        isLoading: true,
        error: null,
      }))

      try {
        let requestedPages = pages

        do {
          pendingPagesRef.current = 0

          const previousOldestSequence =
            oldestSequenceRef.current

          let incoming: Message[] = []
          let totalCount = 0

          for (let page = 1; ; page++) {
            const result = await listMessages(
              client,
              conversationId,
              {
                page,
                pageSize: PAGE_SIZE,
              },
              controller.signal,
            )

            if (controller.signal.aborted) {
              return
            }

            incoming = mergeMessages(
              incoming,
              result.items,
            )

            totalCount = result.totalCount

            const oldestIncomingSequence =
              incoming[0]?.sequenceNumber

            const reachedPreviousHistory =
              previousOldestSequence === null
              || (
                oldestIncomingSequence !== undefined
                && oldestIncomingSequence
                  <= previousOldestSequence
              )

            const loadedRequestedPages =
              page >= requestedPages

            const reachedEnd =
              result.items.length === 0
              || page * PAGE_SIZE >= totalCount

            if (
              reachedEnd
              || (
                loadedRequestedPages
                && reachedPreviousHistory
              )
            ) {
              break
            }
          }

          if (controller.signal.aborted) {
            return
          }

          const hasGap = incoming.some(
            (message, index) =>
              index > 0
              && message.sequenceNumber
                !== incoming[index - 1].sequenceNumber + 1,
          )

          if (hasGap) {
            throw new Error(
              messagingMessages.loadMessagesFailed,
            )
          }

          oldestSequenceRef.current =
            incoming[0]?.sequenceNumber ?? null

          setHistory((current) => ({
            conversationId,
            messages: mergeMessages(
              current.conversationId === conversationId
                ? current.messages
                : [],
              incoming,
            ),
            totalCount: Math.max(
              totalCount,
              current.conversationId === conversationId
                ? current.totalCount
                : 0,
            ),
            isLoading: true,
            error: null,
          }))

          requestedPages = Math.max(
            requestedPages,
            pendingPagesRef.current,
          )
        } while (
          pendingPagesRef.current > 0
          && !controller.signal.aborted
        )
      } catch (error: unknown) {
        if (controller.signal.aborted) {
          return
        }

        setHistory((current) => ({
          ...current,
          isLoading: false,
          error:
            error instanceof Error
              ? error
              : new Error(
                  messagingMessages.loadMessagesFailed,
                ),
        }))
      } finally {
        if (requestRef.current === controller) {
          requestRef.current = null
          pendingPagesRef.current = 0

          if (!controller.signal.aborted) {
            setHistory((current) => ({
              ...current,
              isLoading: false,
            }))
          }
        }
      }
    },
    [client, conversationId],
  )

  useEffect(() => {
    generationRef.current += 1
    loadedPagesRef.current = 1
    oldestSequenceRef.current = null
    pendingPagesRef.current = 0

    const generation = generationRef.current

    sendingRef.current = false

    async function initializeHistory() {
      await Promise.resolve()

      if (generation !== generationRef.current) {
        return
      }

      setHistory(initialHistory(conversationId))
      setSendError(null)
      setReadError(null)
      setIsSending(false)

      if (conversationId) {
        await loadHistory(1)
      }
    }

    void initializeHistory()

    return () => {
      generationRef.current += 1
      requestRef.current?.abort()
      requestRef.current = null
      pendingPagesRef.current = 0
    }
  }, [conversationId, loadHistory])

  const reload = useCallback(() => {
    return loadHistory(loadedPagesRef.current)
  }, [loadHistory])

  const loadOlderMessages = useCallback(
    async () => {
      const oldestSequence =
        oldestSequenceRef.current

      if (oldestSequence === null) {
        await loadHistory(1)
        return
      }

      const nextOldestSequence = Math.max(
        1,
        oldestSequence - PAGE_SIZE,
      )

      oldestSequenceRef.current =
        nextOldestSequence

      loadedPagesRef.current += 1

      await loadHistory(
        loadedPagesRef.current,
      )
    },
    [loadHistory],
  )

  const send = useCallback(
    async (content: string): Promise<boolean> => {
      if (!conversationId || sendingRef.current) {
        return false
      }

      const trimmedContent = content.trim()

      setSendError(null)

      if (!trimmedContent) {
        setSendError(
          new Error(messagingMessages.emptyMessage),
        )
        return false
      }

      if (content.length > MAX_MESSAGE_LENGTH) {
        setSendError(
          new Error(messagingMessages.messageTooLong),
        )
        return false
      }

      const generation = generationRef.current

      sendingRef.current = true
      setIsSending(true)

      try {
        const message = await sendMessageRequest(
          client,
          conversationId,
          { content: trimmedContent },
        )

        if (generation !== generationRef.current) {
          return true
        }

        setHistory((current) => {
          if (current.conversationId !== conversationId) {
            return current
          }

          const messages = mergeMessages(
            current.messages,
            [message],
          )

          return {
            ...current,
            messages,
            totalCount: Math.max(
              current.totalCount,
              message.sequenceNumber,
            ),
          }
        })

        void loadHistory(
          loadedPagesRef.current,
        )

        return true
      } catch (error: unknown) {
        if (generation === generationRef.current) {
          setSendError(
            error instanceof Error
              ? error
              : new Error(messagingMessages.sendFailed),
          )
        }

        return false
      } finally {
        if (generation === generationRef.current) {
          sendingRef.current = false
          setIsSending(false)
        }
      }
    },
    [client, conversationId, loadHistory],
  )

  const markAsRead = useCallback(
    async (lastReadSequence: number): Promise<boolean> => {
      if (!conversationId || lastReadSequence <= 0) {
        return false
      }

      const generation = generationRef.current

      setReadError(null)

      try {
        await markConversationAsRead(
          client,
          conversationId,
          { lastReadSequence },
        )

        return true
      } catch (error: unknown) {
        if (generation === generationRef.current) {
          setReadError(
            error instanceof Error
              ? error
              : new Error(messagingMessages.markAsReadFailed),
          )
        }

        return false
      }
    },
    [client, conversationId],
  )

  const clearSendError = useCallback(() => {
    setSendError(null)
  }, [])

  const visibleHistory =
    history.conversationId === conversationId
      ? history
      : initialHistory(conversationId)

  return {
    messages: visibleHistory.messages,
    totalCount: visibleHistory.totalCount,
    isLoading: visibleHistory.isLoading,
    loadError: visibleHistory.error,

    hasOlderMessages:
      visibleHistory.messages.length < visibleHistory.totalCount,

    isSending,
    sendError,
    readError,

    send,
    markAsRead,
    reload,
    loadOlderMessages,
    clearSendError,
  }
}