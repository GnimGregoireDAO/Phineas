import { expect, it, vi } from 'vitest'
import { IceCandidateBuffer } from './iceCandidateBuffer'

it('drops candidates for retired ICE fragments and keeps early candidates for the next SDP', async () => {
  const buffer = new IceCandidateBuffer()
  const connection = {
    signalingState: 'stable',
    remoteDescription: { sdp: 'a=ice-ufrag:current\r\n' },
    addIceCandidate: vi.fn(async () => {}),
  }
  const peer = connection as unknown as RTCPeerConnection
  const obsolete = { candidate: 'candidate:1 ufrag previous' }
  const early = { candidate: 'candidate:2 ufrag next' }

  buffer.enqueue(obsolete)
  buffer.discardFragments(new Set(['previous']))
  await buffer.add(peer, obsolete)
  await buffer.add(peer, early)
  expect(buffer.size).toBe(1)
  expect(connection.addIceCandidate).not.toHaveBeenCalled()

  connection.remoteDescription.sdp = 'a=ice-ufrag:next\r\n'
  await buffer.flush(peer)
  expect(connection.addIceCandidate).toHaveBeenCalledExactlyOnceWith(early)
  expect(buffer.size).toBe(0)
})
