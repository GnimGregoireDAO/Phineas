import { useCallback, useRef, useState } from 'react'
import { useApiClient } from '../../shared/api/useApiClient'
import { useMessagingResource } from './useMessagingResource'
import { createConversation, listConversations } from './api'
import { messagingMessages } from './messages'
import type { Conversation } from './types'

const PAGE_SIZE = 20

export function useConversations() {
  const client = useApiClient()

  const [page, setPage] = useState(1)

  const [selectedConversationId, setSelectedConversationId] =
    useState<string | null>(null)

  const [isCreating, setIsCreating] = useState(false)

  const [creationError, setCreationError] =
    useState<Error | null>(null)

  const creationInProgress = useRef(false)

  const loadConversations = useCallback(
    (signal: AbortSignal) =>
      listConversations(
        client,
        {
          page,
          pageSize: PAGE_SIZE,
        },
        signal,
      ),
    [client, page],
  )

  const resource = useMessagingResource(
    loadConversations,
  )

  const { reload } = resource

  const conversations =
    resource.status === 'ready'
      ? resource.data.items
      : []

  const totalCount =
    resource.status === 'ready'
      ? resource.data.totalCount
      : 0

  const totalPages = Math.max(
    1,
    Math.ceil(totalCount / PAGE_SIZE),
  )

  const selectConversation = useCallback(
    (conversationId: string | null) => {
      setSelectedConversationId(conversationId)
    },
    [],
  )

  const clearCreationError = useCallback(() => {
    setCreationError(null)
  }, [])

  const startConversation = useCallback(
    async (recipientId: string): Promise<Conversation | null> => {
      if (creationInProgress.current) {
        return null
      }

      creationInProgress.current = true

      setIsCreating(true)
      setCreationError(null)

      try {
        const conversation = await createConversation(
          client,
          { recipientId },
        )

        setSelectedConversationId(conversation.id)
        setPage(1)



        return conversation
      } catch (error: unknown) {
        setCreationError(
          error instanceof Error
            ? error
            : new Error(
                messagingMessages.createConversationFailed,
              ),
        )

        return null
      } finally {
        creationInProgress.current = false
        setIsCreating(false)
      }
    },
    [client],
  )

  return {
    resource,
    conversations,
    page,
    pageSize: PAGE_SIZE,
    totalCount,
    totalPages,
    setPage,
    selectedConversationId,
    selectConversation,
    startConversation,
    isCreating,
    creationError,
    clearCreationError,
    reload,
  }
}