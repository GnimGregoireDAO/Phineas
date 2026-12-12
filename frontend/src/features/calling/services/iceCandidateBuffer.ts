import type {
  IceCandidateEvent,
} from '../types'

export const MAX_PENDING_ICE_CANDIDATES = 256

function isConnectionClosed(
  connection: RTCPeerConnection,
): boolean {
  return connection.signalingState === 'closed'
}

export function toIceCandidateInit(
  event: IceCandidateEvent,
): RTCIceCandidateInit {
  return {
    candidate: event.candidate,
    sdpMid: event.sdpMid,
    sdpMLineIndex: event.sdpMLineIndex,
    usernameFragment: event.usernameFragment,
  }
}

export function getIceUsernameFragments(
  sdp: string,
): Set<string> {
  const fragments = new Set<string>()

  for (const line of sdp.split(/\r?\n/)) {
    if (line.startsWith('a=ice-ufrag:')) {
      const fragment = line
        .slice('a=ice-ufrag:'.length)
        .trim()

      if (fragment) {
        fragments.add(fragment)
      }
    }
  }

  return fragments
}

export function getCandidateUsernameFragment(
  candidate: RTCIceCandidateInit,
): string | null {
  if (candidate.usernameFragment) {
    return candidate.usernameFragment
  }

  const match = candidate.candidate?.match(
    /(?:^|\s)ufrag\s+(\S+)/,
  )

  return match?.[1] ?? null
}

export class IceCandidateBuffer {
  private candidates: RTCIceCandidateInit[] = []
  private discardedFragments = new Set<string>()

  get size(): number {
    return this.candidates.length
  }

  // Store a candidate until the remote SDP is available.

  enqueue(candidate: RTCIceCandidateInit): void {
    if (!candidate.candidate) {
      return
    }

    if (candidate.candidate.length > 4096) {
      throw new Error('Invalid ICE candidate.')
    }

    const fragment = getCandidateUsernameFragment(candidate)
    if (fragment && this.discardedFragments.has(fragment)) {
      return
    }

    const duplicate = this.candidates.some(
      (existing) =>
        existing.candidate === candidate.candidate &&
        existing.sdpMid === candidate.sdpMid &&
        existing.sdpMLineIndex === candidate.sdpMLineIndex &&
        existing.usernameFragment === candidate.usernameFragment,
    )

    if (duplicate) {
      return
    }

    if (
      this.candidates.length >=
      MAX_PENDING_ICE_CANDIDATES
    ) {
      throw new Error('ICE candidate buffer is full.')
    }

    this.candidates.push(candidate)
  }

  // Apply pending candidates in their arrival order.

  async flush(
    connection: RTCPeerConnection,
  ): Promise<void> {
    if (
      !connection.remoteDescription ||
      isConnectionClosed(connection)
    ) {
      return
    }

    const fragments = getIceUsernameFragments(
      connection.remoteDescription.sdp,
    )

    const pending = this.candidates

    this.candidates = []

    for (const candidate of pending) {
      if (isConnectionClosed(connection)) {
        this.clear()
        return
      }

      const fragment =
        getCandidateUsernameFragment(candidate)

      if (
        fragment &&
        !fragments.has(fragment)
      ) {
        this.enqueue(candidate)
        continue
      }

      await connection.addIceCandidate(candidate)
    }
  }

  // Add a candidate or store it temporarily.

  async add(
    connection: RTCPeerConnection,
    candidate: RTCIceCandidateInit,
  ): Promise<void> {
    if (connection.signalingState === 'closed') {
      return
    }

    this.enqueue(candidate)

    if (connection.remoteDescription) {
      await this.flush(connection)
    }
  }

  acceptFragments(fragments: Set<string>): void {
    for (const fragment of fragments) {
      this.discardedFragments.delete(fragment)
    }
  }

  discardFragments(
    fragments: Set<string>,
  ): void {
    for (const fragment of fragments) {
      this.discardedFragments.add(fragment)
    }

    for (const fragment of this.discardedFragments) {
      if (this.discardedFragments.size <= MAX_PENDING_ICE_CANDIDATES) {
        break
      }
      this.discardedFragments.delete(fragment)
    }

    this.candidates = this.candidates.filter(
      (candidate) => {
        const fragment =
          getCandidateUsernameFragment(candidate)

        return !fragment || !fragments.has(fragment)
      },
    )
  }

  // Discard candidates from an obsolete connection.

  clear(): void {
    this.candidates = []
    this.discardedFragments.clear()
  }
}
