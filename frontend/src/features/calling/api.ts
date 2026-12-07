
import type { ApiClient } from '../../shared/api/useApiClient'

import type {
  CallResponse,
  InitiateCallInput,
  CallEndpointInput,
  MediaConnectionInput,
  MissedCallCountResponse,
  CallHistoryPaginationParams,
  PagedCallHistory,
} from './types'

// Pagination

function createPaginationQuery(
  params: CallHistoryPaginationParams,
): URLSearchParams {
  const query = new URLSearchParams()

  query.set('page', String(params.page ?? 1))
  query.set('pageSize', String(params.pageSize ?? 20))

  return query
}

// Call lifecycle

export function initiateCall(
  client: ApiClient,
  input: InitiateCallInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    '/calls',
    { body: input, signal },
  )
}

export async function getCurrentCall(
  client: ApiClient,
  signal?: AbortSignal,
): Promise<CallResponse | null> {
  const call = await client.get<CallResponse | undefined>(
    '/calls/current',
    { signal },
  )

  return call ?? null
}

export function getCall(
  client: ApiClient,
  callId: string,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.get<CallResponse>(
    `/calls/${callId}`,
    { signal },
  )
}

export function acceptCall(
  client: ApiClient,
  callId: string,
  input: CallEndpointInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/accept`,
    { body: input, signal },
  )
}

export function declineCall(
  client: ApiClient,
  callId: string,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/decline`,
    { signal },
  )
}

export function cancelCall(
  client: ApiClient,
  callId: string,
  input: CallEndpointInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/cancel`,
    { body: input, signal },
  )
}

export function endCall(
  client: ApiClient,
  callId: string,
  input: CallEndpointInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/end`,
    { body: input, signal },
  )
}

// Media connection

export function confirmMediaConnection(
  client: ApiClient,
  callId: string,
  input: MediaConnectionInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/media-connected`,
    { body: input, signal },
  )
}

export function recordCallHeartbeat(
  client: ApiClient,
  callId: string,
  input: MediaConnectionInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/heartbeat`,
    { body: input, signal },
  )
}

export function startCallReconnection(
  client: ApiClient,
  callId: string,
  input: MediaConnectionInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/reconnect`,
    { body: input, signal },
  )
}

export function reportMediaFailure(
  client: ApiClient,
  callId: string,
  input: MediaConnectionInput,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/media-failed`,
    { body: input, signal },
  )
}

// Call history

export function listCallHistory(
  client: ApiClient,
  conversationId: string,
  params: CallHistoryPaginationParams = {},
  signal?: AbortSignal,
): Promise<PagedCallHistory> {
  const query = createPaginationQuery(params)

  return client.get<PagedCallHistory>(
    `/conversations/${conversationId}/calls?${query.toString()}`,
    { signal },
  )
}

// Missed calls

export function markMissedCallAsRead(
  client: ApiClient,
  callId: string,
  signal?: AbortSignal,
): Promise<CallResponse> {
  return client.post<CallResponse>(
    `/calls/${callId}/read`,
    { signal },
  )
}

export function countUnreadMissedCalls(
  client: ApiClient,
  signal?: AbortSignal,
): Promise<MissedCallCountResponse> {
  return client.get<MissedCallCountResponse>(
    '/calls/missed/unread-count',
    { signal },
  )
}

export interface TurnCredentials {
  urls: string[]
  username: string
  credential: string
  expiresAt: string
}

export function getCallIceServers(
  client: ApiClient,
  callId: string,
  input: MediaConnectionInput,
  signal?: AbortSignal,
): Promise<TurnCredentials | undefined> {
  return client.post<TurnCredentials | undefined>(
    `/calls/${callId}/ice-servers`,
    { body: input, signal },
  )
}
