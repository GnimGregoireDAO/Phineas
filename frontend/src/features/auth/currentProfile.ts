import { createContext, useContext } from 'react'
import type { RoleName } from '../../shared/roles'

export interface AppUserProfile {
  id: string
  email: string
  displayName: string
  isActive: boolean
  roles: string[]
}

export type ProfileState =
  | { status: 'syncing' }
  | { status: 'failed'; message: string }
  | { status: 'ready'; profile: AppUserProfile }

export interface CurrentProfileContextValue {
  state: ProfileState
  reload: () => void
}

export interface CurrentProfile extends CurrentProfileContextValue {
  hasRole: (...roles: RoleName[]) => boolean
}

export const CurrentProfileContext =
  createContext<CurrentProfileContextValue | null>(null)

export function useCurrentProfile(): CurrentProfile {
  const value = useContext(CurrentProfileContext)
  if (!value) {
    throw new Error('useCurrentProfile must be used inside CurrentProfileProvider.')
  }

  const { state } = value

  return {
    ...value,
    // UX only: the API enforces the real authorization.
    hasRole: (...roles) =>
      state.status === 'ready'
      && roles.some((role) => state.profile.roles.includes(role)),
  }
}
