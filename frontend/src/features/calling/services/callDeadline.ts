
import type { CallResponse } from '../types'

export function getCallDeadline(
  call: CallResponse,
): string | null {
  switch (call.status) {
    case 'Ringing':
      return call.ringingExpiresAt

    case 'Connecting':
      return call.connectionExpiresAt

    case 'Reconnecting':
      return call.reconnectionExpiresAt

    default:
      return null
  }
}

export function getRemainingCallTime(
  call: CallResponse,
): number | null {
  const deadline = getCallDeadline(call)

  if (!deadline) {
    return null
  }

  const expiresAt = Date.parse(deadline)
  const serverTime = Date.parse(call.serverTime)

  if (
    !Number.isFinite(expiresAt) ||
    !Number.isFinite(serverTime)
  ) {
    throw new Error('Invalid call deadline.')
  }

  return Math.max(0, expiresAt - serverTime)
}

export function createLocalCallDeadline(
  call: CallResponse,
): number | null {
  const remainingTime = getRemainingCallTime(call)

  if (remainingTime === null) {
    return null
  }

  return performance.now() + remainingTime
}

export function hasCallDeadlineExpired(
  deadline: number | null,
): boolean {
  return (
    deadline !== null &&
    performance.now() >= deadline
  )
}
