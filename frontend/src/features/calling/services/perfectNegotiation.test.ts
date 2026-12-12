import { describe, expect, it, vi } from 'vitest'
import { PerfectNegotiation } from './perfectNegotiation'

function setup(polite = false) {
  const peer = {
    signalingState: 'stable',
    localDescription: null as RTCSessionDescriptionInit | null,
    setLocalDescription: vi.fn(async (description?: RTCSessionDescriptionInit) => {
      if (description?.type === 'rollback') {
        peer.signalingState = 'stable'
        peer.localDescription = null
        return
      }

      const answering = peer.signalingState === 'have-remote-offer'
      peer.localDescription = {
        type: answering ? 'answer' : 'offer',
        sdp: answering ? 'local answer' : 'local offer',
      }
      peer.signalingState = answering ? 'stable' : 'have-local-offer'
    }),
    setRemoteDescription: vi.fn(async (description: RTCSessionDescriptionInit) => {
      peer.signalingState = description.type === 'offer' ? 'have-remote-offer' : 'stable'
    }),
  }

  const send = vi.fn(async (
    _description: RTCSessionDescriptionInit & { negotiationId: string },
  ) => {})
  const negotiation = new PerfectNegotiation({
    connection: peer as unknown as RTCPeerConnection,
    polite,
    sendDescription: send,
  })

  return { negotiation, peer, send }
}

const remoteOffer = {
  type: 'offer',
  sdp: 'remote offer',
  negotiationId: 'remote-offer',
} as const

describe('PerfectNegotiation recovery', () => {
  it('retries the original offer and accepts only its matching answer once', async () => {
    const { negotiation, peer, send } = setup()
    send.mockRejectedValueOnce(new Error('transport interrupted'))
    await expect(negotiation.negotiate()).rejects.toThrow('transport interrupted')
    const [offer] = send.mock.calls[0]

    await negotiation.retryOffer()
    expect(send.mock.calls[1][0]).toEqual(offer)
    expect(peer.setLocalDescription).toHaveBeenCalledTimes(1)

    const answer = { type: 'answer', sdp: 'remote answer' } as const
    await expect(negotiation.receiveDescription({
      ...answer,
      negotiationId: 'another-offer',
    })).resolves.toBe('stale')
    expect(peer.setRemoteDescription).not.toHaveBeenCalled()

    const matchingAnswer = { ...answer, negotiationId: offer.negotiationId }
    await expect(negotiation.receiveDescription(matchingAnswer)).resolves.toBe('applied')
    await expect(negotiation.receiveDescription(matchingAnswer)).resolves.toBe('stale')
    expect(peer.setRemoteDescription).toHaveBeenCalledTimes(1)
    expect(negotiation.hasPendingOffer).toBe(false)
  })

  it('replays the cached answer after a failed send without applying SDP twice', async () => {
    const { negotiation, peer, send } = setup(true)
    send.mockRejectedValueOnce(new Error('answer lost'))
    await expect(negotiation.receiveDescription(remoteOffer)).rejects.toThrow('answer lost')

    await expect(negotiation.receiveDescription(remoteOffer)).resolves.toBe('replayed')
    expect(send.mock.calls[1][0]).toEqual(send.mock.calls[0][0])
    expect(send.mock.calls[1][0].negotiationId).toBe(remoteOffer.negotiationId)
    expect(peer.setLocalDescription).toHaveBeenCalledTimes(1)
    expect(peer.setRemoteDescription).toHaveBeenCalledTimes(1)

    await negotiation.receiveDescription({ ...remoteOffer, negotiationId: 'newer-offer' })
    await expect(negotiation.receiveDescription(remoteOffer)).resolves.toBe('stale')
    expect(peer.setRemoteDescription).toHaveBeenCalledTimes(2)
  })

  it('abandons the polite peer offer when a collision is accepted', async () => {
    const { negotiation, peer, send } = setup(true)
    await negotiation.negotiate()
    const [abandonedOffer] = send.mock.calls[0]

    await expect(negotiation.receiveDescription(remoteOffer)).resolves.toBe('applied')
    await expect(negotiation.receiveDescription({
      type: 'answer',
      sdp: 'late answer',
      negotiationId: abandonedOffer.negotiationId,
    })).resolves.toBe('stale')
    expect(peer.setRemoteDescription).toHaveBeenCalledTimes(1)
    expect(negotiation.hasPendingOffer).toBe(false)
  })

  it('does not apply a retransmitted offer discarded during an impolite collision', async () => {
    const { negotiation, peer, send } = setup()
    await negotiation.negotiate()
    await expect(negotiation.receiveDescription(remoteOffer)).resolves.toBe('ignored')
    await negotiation.receiveDescription({
      type: 'answer',
      sdp: 'winning answer',
      negotiationId: send.mock.calls[0][0].negotiationId,
    })
    await expect(negotiation.receiveDescription(remoteOffer)).resolves.toBe('stale')
    expect(peer.setRemoteDescription).toHaveBeenCalledTimes(1)
  })

  it('rolls back an unanswered renegotiation after five sends without closing the peer', async () => {
    const { negotiation, peer, send } = setup()
    await negotiation.receiveDescription(remoteOffer)
    send.mockClear()
    await negotiation.negotiate()

    for (let attempt = 0; attempt < 4; attempt++) {
      await expect(negotiation.retryOffer()).resolves.toBe(false)
    }

    await expect(negotiation.retryOffer()).resolves.toBe(true)
    expect(send).toHaveBeenCalledTimes(5)
    expect(peer.setLocalDescription).toHaveBeenLastCalledWith({ type: 'rollback' })
    expect(peer.signalingState).toBe('stable')
    expect(negotiation.hasPendingOffer).toBe(false)
  })
})
