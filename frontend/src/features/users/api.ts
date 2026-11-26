import type { ApiClient } from '../../shared/api/useApiClient'
import type { User } from './types'

export function listUsers(client: ApiClient, signal?: AbortSignal): Promise<User[]> {
  return client.get<User[]>('/users', { signal })
}

export function assignRole(
  client: ApiClient,
  userId: string,
  roleName: string,
): Promise<User> {
  return client.put<User>(`/users/${userId}/role`, { body: { roleName } })
}
