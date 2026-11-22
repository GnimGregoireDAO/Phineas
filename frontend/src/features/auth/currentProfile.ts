import { createContext, useContext } from 'react'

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

export const roleLabels: Record<string, string> = {
  Director: 'Directeur ventes / F&A',
  SalesAdvisor: 'Conseiller aux ventes',
  MechanicPreparer: 'Mécanicien / préparateur',
}

export const CurrentProfileContext =
  createContext<CurrentProfileContextValue | null>(null)

export function useCurrentProfile(): CurrentProfileContextValue {
  const value = useContext(CurrentProfileContext)
  if (!value) {
    throw new Error('useCurrentProfile must be used inside CurrentProfileProvider.')
  }

  return value
}
