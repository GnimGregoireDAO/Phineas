import { useAuth, useUser } from '@clerk/react'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { ApiError, toApiError } from './ApiError'
import {
  CurrentProfileContext,
  type AppUserProfile,
  type ProfileState,
} from './currentProfile'

const apiBaseUrl = (
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5131/api/v1'
).replace(/\/+$/, '')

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
  const { getToken, signOut } = useAuth()
  const { isLoaded, user } = useUser()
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
        const token = await getToken()
        if (!token) {
          throw new Error('La session Clerk ne fournit pas de jeton d’accès.')
        }

        // No body: the API derives identity from the signed token only.
        const response = await fetch(`${apiBaseUrl}/auth/me`, {
          method: 'PUT',
          headers: {
            Authorization: `Bearer ${token}`,
            Accept: 'application/json',
          },
          signal: controller.signal,
        })

        if (response.status === 401) {
          await signOut({ redirectUrl: '/login?expired=1' })
          return
        }
        if (!response.ok) {
          throw await toApiError(response)
        }

        const responseBody: unknown = await response.json()
        if (!isAppUserProfile(responseBody)) {
          throw new Error('L’API a retourné un profil utilisateur invalide.')
        }

        setState({ status: 'ready', profile: responseBody })
      } catch (error) {
        if (controller.signal.aborted) {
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
  }, [attempt, getToken, isLoaded, signOut, userId])

  const value = useMemo(() => ({ state, reload }), [state, reload])

  return (
    <CurrentProfileContext.Provider value={value}>
      {children}
    </CurrentProfileContext.Provider>
  )
}
