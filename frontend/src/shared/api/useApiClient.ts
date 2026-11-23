import { useAuth } from '@clerk/react'
import { useCallback, useMemo } from 'react'
import { apiBaseUrl } from './apiConfig'
import { ApiError, toApiError } from './ApiError'

export interface RequestOptions {
  body?: unknown
  signal?: AbortSignal
}

export interface ApiClient {
  get: <T>(path: string, options?: RequestOptions) => Promise<T>
  post: <T>(path: string, options?: RequestOptions) => Promise<T>
  put: <T>(path: string, options?: RequestOptions) => Promise<T>
  del: <T>(path: string, options?: RequestOptions) => Promise<T>
}

export function useApiClient(): ApiClient {
  const { getToken } = useAuth()

  const request = useCallback(
    async <T>(method: string, path: string, options: RequestOptions = {}): Promise<T> => {
      const token = await getToken()
      if (!token) {
        throw new ApiError(401, 'La session Clerk ne fournit pas de jeton d’accès.')
      }

      const hasBody = options.body !== undefined
      const headers: Record<string, string> = {
        Authorization: `Bearer ${token}`,
        Accept: 'application/json',
      }
      if (hasBody) {
        headers['Content-Type'] = 'application/json'
      }

      const response = await fetch(`${apiBaseUrl}${path}`, {
        method,
        headers,
        body: hasBody ? JSON.stringify(options.body) : undefined,
        signal: options.signal,
      })

      if (!response.ok) {
        throw await toApiError(response)
      }
      if (response.status === 204) {
        return undefined as T
      }

      return (await response.json()) as T
    },
    [getToken],
  )

  return useMemo(
    () => ({
      get: (path, options) => request('GET', path, options),
      post: (path, options) => request('POST', path, options),
      put: (path, options) => request('PUT', path, options),
      del: (path, options) => request('DELETE', path, options),
    }),
    [request],
  )
}
