import { renderHook } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from './ApiError'
import { useApiClient } from './useApiClient'

const getToken = vi.fn()

vi.mock('@clerk/react', () => ({
  useAuth: () => ({ getToken }),
}))

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

describe('useApiClient', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
    getToken.mockReset()
  })

  it('sends the bearer token and parses the JSON response', async () => {
    getToken.mockResolvedValue('token-123')
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({ ok: true }))
    vi.stubGlobal('fetch', fetchMock)
    const { result } = renderHook(() => useApiClient())

    const data = await result.current.get<{ ok: boolean }>('/dashboard')

    expect(data).toEqual({ ok: true })
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toMatch(/\/dashboard$/)
    expect(init.headers).toMatchObject({ Authorization: 'Bearer token-123' })
    expect(init.headers).not.toHaveProperty('Content-Type')
  })

  it('sends a JSON body with its content type', async () => {
    getToken.mockResolvedValue('token-123')
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse({}))
    vi.stubGlobal('fetch', fetchMock)
    const { result } = renderHook(() => useApiClient())

    await result.current.post('/things', { body: { name: 'x' } })

    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(init.headers).toMatchObject({ 'Content-Type': 'application/json' })
    expect(init.body).toBe(JSON.stringify({ name: 'x' }))
  })

  it('maps a Problem Details response to an ApiError', async () => {
    getToken.mockResolvedValue('token-123')
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        jsonResponse({ title: 'Account conflict', detail: 'Conflit de compte.' }, 409),
      ),
    )
    const { result } = renderHook(() => useApiClient())

    const failure = await result.current.put('/auth/me').catch((error: unknown) => error)

    expect(failure).toBeInstanceOf(ApiError)
    expect(failure).toMatchObject({ status: 409, detail: 'Conflit de compte.', title: 'Account conflict' })
  })

  it('returns undefined for a 204 response', async () => {
    getToken.mockResolvedValue('token-123')
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })))
    const { result } = renderHook(() => useApiClient())

    await expect(result.current.del('/things/1')).resolves.toBeUndefined()
  })

  it('throws a 401 ApiError without a token and never calls the API', async () => {
    getToken.mockResolvedValue(null)
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)
    const { result } = renderHook(() => useApiClient())

    await expect(result.current.get('/dashboard')).rejects.toMatchObject({ status: 401 })
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
