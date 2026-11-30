import { currentLanguage } from '../../i18n'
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
  postForm: <T>(path: string, form: FormData, options?: Omit<RequestOptions, 'body'>) => Promise<T>
  getBlob: (path: string, options?: Omit<RequestOptions, 'body'>) => Promise<Blob>
}

type ResponseKind = 'json' | 'blob'

export function useApiClient(): ApiClient {
  const { getToken } = useAuth()

  const request = useCallback(
    async <T>(
      method: string,
      path: string,
      options: RequestOptions = {},
      responseKind: ResponseKind = 'json',
    ): Promise<T> => {
      const token = await getToken()
      if (!token) {
        throw new ApiError(401, 'La session Clerk ne fournit pas de jeton d’accès.')
      }

      const hasBody = options.body !== undefined
      const isForm = typeof FormData !== 'undefined' && options.body instanceof FormData
      const headers: Record<string, string> = {
        Authorization: `Bearer ${token}`,
        Accept: responseKind === 'json' ? 'application/json' : '*/*',
        'Accept-Language': currentLanguage(),
      }
      if (hasBody && !isForm) {
        headers['Content-Type'] = 'application/json'
      }

      const response = await fetch(`${apiBaseUrl}${path}`, {
        method,
        headers,
        body: !hasBody ? undefined : isForm ? (options.body as FormData) : JSON.stringify(options.body),
        signal: options.signal,
      })

      if (!response.ok) {
        throw await toApiError(response)
      }
      if (responseKind === 'blob') {
        return (await response.blob()) as T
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
      postForm: (path, form, options) => request('POST', path, { ...options, body: form }),
      getBlob: (path, options) => request<Blob>('GET', path, options, 'blob'),
    }),
    [request],
  )
}