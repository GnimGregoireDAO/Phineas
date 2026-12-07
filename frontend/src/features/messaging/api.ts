import type { ApiClient } from '../../shared/api/useApiClient'

import type {
  Conversation,
  CreateConversationInput,
  MarkAsReadInput,
  MarkAsReadResponse,
  Message,
  MessagingUserSearchParams,
  PagedConversations,
  PagedMessages,
  PagedMessagingUsers,
  PaginationParams,
  SendMessageInput,
} from './types'

function createPaginationQuery(
  params: PaginationParams,
): URLSearchParams {
  const query = new URLSearchParams()

  query.set('page', String(params.page ?? 1))
  query.set('pageSize', String(params.pageSize ?? 20))

  return query
}

export function listConversations(
  client: ApiClient,
  params: PaginationParams = {},
  signal?: AbortSignal,
): Promise<PagedConversations> {
  const query = createPaginationQuery(params)

  return client.get<PagedConversations>(
    `/conversations?${query.toString()}`,
    { signal },
  )
}

export function getConversation(
  client: ApiClient,
  conversationId: string,
  signal?: AbortSignal,
): Promise<Conversation> {
  return client.get<Conversation>(
    `/conversations/${conversationId}`,
    { signal },
  )
}

export function createConversation(
  client: ApiClient,
  input: CreateConversationInput,
): Promise<Conversation> {
  return client.post<Conversation>(
    '/conversations',
    { body: input },
  )
}

export function listMessages(
  client: ApiClient,
  conversationId: string,
  params: PaginationParams = {},
  signal?: AbortSignal,
): Promise<PagedMessages> {
  const query = createPaginationQuery(params)

  return client.get<PagedMessages>(
    `/conversations/${conversationId}/messages?${query.toString()}`,
    { signal },
  )
}

export function sendMessage(
  client: ApiClient,
  conversationId: string,
  input: SendMessageInput,
): Promise<Message> {
  return client.post<Message>(
    `/conversations/${conversationId}/messages`,
    { body: input },
  )
}

export function markConversationAsRead(
  client: ApiClient,
  conversationId: string,
  input: MarkAsReadInput,
): Promise<MarkAsReadResponse> {
  return client.put<MarkAsReadResponse>(
    `/conversations/${conversationId}/read`,
    { body: input },
  )
}

export function listMessagingUsers(
  client: ApiClient,
  params: MessagingUserSearchParams = {},
  signal?: AbortSignal,
): Promise<PagedMessagingUsers> {
  const query = createPaginationQuery(params)

  if (params.search?.trim()) {
    query.set('search', params.search.trim())
  }

  return client.get<PagedMessagingUsers>(
    `/messaging/users?${query.toString()}`,
    { signal },
  )
}