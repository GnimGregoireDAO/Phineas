import { render, type RenderOptions } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { vi } from 'vitest'
import { CurrentProfileContext, type ProfileState } from '../features/auth/currentProfile'
import { ApiError } from '../shared/api/ApiError'
import type { RoleName } from '../shared/roles'

export interface ProviderOptions {
  route?: string
  roles?: RoleName[]
  profileState?: ProfileState
}

export function readyProfile(roles: RoleName[] = ['Director']): ProfileState {
  return {
    status: 'ready',
    profile: {
      id: 'u1',
      email: 'staff@example.com',
      displayName: 'Staff Test',
      isActive: true,
      roles,
    },
  }
}

export function renderWithProviders(
  ui: ReactElement,
  { route = '/', roles = ['Director'], profileState }: ProviderOptions = {},
  options?: Omit<RenderOptions, 'wrapper'>,
) {
  const state = profileState ?? readyProfile(roles)

  return render(
    <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </CurrentProfileContext.Provider>,
    options,
  )
}

export function createFakeApiClient() {
  return {
    get: vi.fn(),
    post: vi.fn(),
    put: vi.fn(),
    del: vi.fn(),
    postForm: vi.fn(),
    getBlob: vi.fn(),
  }
}

export function problem(status: number, detail = 'Problem.'): ApiError {
  return new ApiError(status, detail)
}

export function pending<T>(): Promise<T> {
  return new Promise<T>(() => undefined)
}