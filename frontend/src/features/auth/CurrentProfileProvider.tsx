import { useAuth, useUser } from '@clerk/react'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { ApiError } from '../../shared/api/ApiError'
import { useApiClient } from '../../shared/api/useApiClient'
import {
  CurrentProfileContext,
  type AppUserProfile,
  type ProfileState,
} from './currentProfile'

function isAppUserProfile(value: unknown): value is AppUserProfile {
  if (typeof value !== 'object' || value === null) {
    return false
  }

  const profile = value as Record<string, unknown>

  return typeof profile.id === 'string'
    && typeof profile.email === 'string'
    && typeof profile.displayName === 'string'
    && typeof profile.isActive === 'boolean'
    && Array.isArray(profile.roles)
    && profile.roles.every((role) => typeof role === 'string')
}

export function CurrentProfileProvider({ children }: { children: ReactNode }) {
  const { signOut } = useAuth()
  const { isLoaded, user } = useUser()
  const api = useApiClient()
  const [state, setState] = useState<ProfileState>({ status: 'syncing' })
  const [attempt, setAttempt] = useState(0)
  const userId = user?.id

  const reload = useCallback(() => setAttempt((current) => current + 1), [])

  useEffect(() => {
    if (!isLoaded || !userId) {
      return
    }

    const controller = new AbortController()

    async function synchronizeProfile() {
      setState({ status: 'syncing' })

      try {
        // No body: the API derives identity from the signed token only.
        const responseBody = await api.put<unknown>('/auth/me', {
          signal: controller.signal,
        })
        if (!isAppUserProfile(responseBody)) {
          throw new Error('L’API a retourné un profil utilisateur invalide.')
        }

        setState({ status: 'ready', profile: responseBody })
      } catch (error) {
        if (controller.signal.aborted) {
          return
        }
        if (error instanceof ApiError && error.status === 401) {
          await signOut({ redirectUrl: '/login?expired=1' })
          return
        }

        const message = error instanceof ApiError
          ? error.detail
          : error instanceof Error
            ? error.message
            : 'Une erreur inattendue est survenue.'
        console.error('Impossible de synchroniser le profil Clerk avec l’API.', error)
        setState({ status: 'failed', message })
      }
    }

    void synchronizeProfile()

    return () => controller.abort()
  }, [api, attempt, isLoaded, signOut, userId])

  const value = useMemo(() => ({ state, reload }), [state, reload])

  return (
    <CurrentProfileContext.Provider value={value}>
      {children}
    </CurrentProfileContext.Provider>
  )
}
