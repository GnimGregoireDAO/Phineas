import i18n from '../../i18n'
import { useCallback, useEffect, useState } from 'react'
import { useApiClient } from '../../shared/api/useApiClient'
import type { User } from './types'

export interface UsersState {
  users: User[] | null
  error: string | null
  submitting: boolean
  assignError: string | null
  reload: () => void
  assignRole: (userId: string, roleName: string) => Promise<void>
}

// The Director owns the list. A load failure is surfaced and retried through
// `reload`; a failed assignment keeps the previous role visible on screen.
export function useUsers(): UsersState {
  const client = useApiClient()
  const [users, setUsers] = useState<User[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [assignError, setAssignError] = useState<string | null>(null)
  const [attempt, setAttempt] = useState(0)

  const reload = useCallback(() => {
    setError(null)
    setAttempt((current) => current + 1)
  }, [])

  useEffect(() => {
    const controller = new AbortController()

    client
      .get<User[]>('/users', { signal: controller.signal })
      .then(setUsers)
      .catch((cause: unknown) => {
        if (!controller.signal.aborted) {
          setUsers(null)
          setError(
            cause instanceof Error
              ? cause.message
              : i18n.t('unexpected'),
          )
        }
      })

    return () => controller.abort()
  }, [client, attempt])

  const assignRole = useCallback(
    async (userId: string, roleName: string) => {
      setSubmitting(true)
      setAssignError(null)

      try {
        await client.put<User>(`/users/${userId}/role`, {
          body: { roleName },
        })
        // Refetch rather than patching local state: the API is the source of
        // truth for roles, and the response ordering must stay consistent.
        setAttempt((current) => current + 1)
      } catch (cause) {
        setAssignError(
          cause instanceof Error
            ? cause.message
            : i18n.t('unexpected'),
        )
      } finally {
        setSubmitting(false)
      }
    },
    [client],
  )

  return { users, error, submitting, assignError, reload, assignRole }
}
