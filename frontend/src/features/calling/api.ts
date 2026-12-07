import type { ApiClient } from '../../shared/api/useApiClient'
import type { CallResponse, CallType, CallTerminationReason } from './types'

export function initiateCall(
  client: ApiClient,
  conversationId: string,
  callType: CallType,
): Promise<CallResponse> {
  return client.post<CallResponse>('/calls', {
    body: { conversationId, callType },
  })
}

export function acceptCall(
  client: ApiClient,
  callId: string,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/accept`, {})
}

export function declineCall(
  client: ApiClient,
  callId: string,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/decline`, {})
}

export function cancelCall(
  client: ApiClient,
  callId: string,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/cancel`, {})
}

export function endCall(
  client: ApiClient,
  callId: string,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/end`, {})
}

export function markCallConnected(
  client: ApiClient,
  callId: string,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/connected`, {})
}

export function failCall(
  client: ApiClient,
  callId: string,
  reason: CallTerminationReason,
): Promise<CallResponse> {
  return client.post<CallResponse>(`/calls/${callId}/failed`, {
    body: { reason },
  })
}
