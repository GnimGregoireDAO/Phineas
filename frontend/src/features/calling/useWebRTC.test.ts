import { act, renderHook } from '@testing-library/react'
import { beforeEach, expect, it, vi } from 'vitest'
import type { ApiClient } from '../../shared/api/useApiClient'
import type { PeerConnectionOptions } from './services/peerConnection'
import type { CallResponse, SessionDescriptionInput } from './types'
import type { useCallingHub } from './useCallingHub'
import { useWebRTC } from './useWebRTC'

const mocks = vi.hoisted(() => ({
  joinCall: vi.fn(async () => {}),
  sendOffer: vi.fn(async (_offer: SessionDescriptionInput) => {}),
  closePeer: vi.fn(),
  releaseMedia: vi.fn(),
  confirmMedia: vi.fn(),
  hubHandlers: {} as NonNullable<Parameters<typeof useCallingHub>[0]>,
  peerHandlers: {} as PeerConnectionOptions,
}))

vi.mock('./useCallingHub', () => ({
  useCallingHub: (handlers: typeof mocks.hubHandlers) => {
    mocks.hubHandlers = handlers
    return { joinCall: mocks.joinCall, sendOffer: mocks.sendOffer, leaveCall: async () => {} }
  },
}))

vi.mock('./useMediaDevices', () => {
  const acquireMedia = async () => new MediaStream()
  return { useMediaDevices: () => ({ acquireMedia, releaseMedia: mocks.releaseMedia }) }
})

vi.mock('./services/peerConnection', () => ({
  DEFAULT_ICE_SERVERS: [],
  attachRemoteTrack: vi.fn(),
  createPeerConnection: (handlers: PeerConnectionOptions) => {
    mocks.peerHandlers = handlers
    return peer
  },
  closePeerConnection: mocks.closePeer,
  attachLocalStream: vi.fn(),
}))

vi.mock('./api', () => ({ confirmMediaConnection: mocks.confirmMedia }))

const peer = {
  signalingState: 'stable',
  connectionState: 'new',
  localDescription: null as RTCSessionDescriptionInit | null,
  currentLocalDescription: null as RTCSessionDescriptionInit | null,
  addTrack: vi.fn(() => ({ track: null })),
  removeTrack: vi.fn(),
  setLocalDescription: vi.fn(async (description?: RTCSessionDescriptionInit) => {
    if (description?.type === 'rollback') {
      peer.localDescription = peer.currentLocalDescription
      peer.signalingState = 'stable'
      return
    }

    peer.localDescription = { type: 'offer', sdp: 'a=ice-ufrag:local\r\n' }
    peer.signalingState = 'have-local-offer'
  }),
  setRemoteDescription: vi.fn(async () => {
    peer.currentLocalDescription = peer.localDescription
    peer.signalingState = 'stable'
  }),
}

beforeEach(() => {
  vi.clearAllMocks()
  peer.signalingState = 'stable'
  peer.connectionState = 'new'
  peer.localDescription = null
  peer.currentLocalDescription = null
})

it('rejoins and resends an active call offer without releasing connected media', async () => {
  vi.useFakeTimers()
  vi.stubGlobal('MediaStream', class {
    getTracks() { return [] }
  })

  const call = {
    id: 'call',
    callerId: 'caller',
    recipientId: 'recipient',
    type: 'Audio',
    status: 'Connecting',
    mediaConnectionGeneration: 1,
    connectionExpiresAt: null,
  } as CallResponse
  mocks.confirmMedia.mockResolvedValue({ ...call, status: 'Active' })
  const onMediaDisconnected = vi.fn()
  const onMediaConnected = vi.fn()
  const onError = vi.fn()
  const { result, unmount } = renderHook(() => useWebRTC({
    client: {} as ApiClient,
    currentUserId: call.callerId,
    endpointId: 'endpoint',
    onMediaConnected,
    onMediaDisconnected,
    onError,
  }))

  try {
    await act(() => result.current.start(call))
    const ready = { callId: call.id, generation: 1, senderId: call.recipientId }
    await act(async () => mocks.hubHandlers.onCallEndpointReady?.(ready))
    const [initialOffer] = mocks.sendOffer.mock.calls[0]
    await act(async () => mocks.hubHandlers.onSdpAnswer?.({
      ...ready,
      type: 'answer',
      sdp: 'a=ice-ufrag:remote\r\n',
      negotiationId: initialOffer.negotiationId,
    }))
    await act(async () => {
      peer.connectionState = 'connected'
      mocks.peerHandlers.onConnectionStateChange?.('connected')
    })
    expect(onMediaConnected).toHaveBeenCalledTimes(1)
    mocks.releaseMedia.mockClear()

    await act(async () => mocks.peerHandlers.onNegotiationNeeded?.())
    const [activeOffer] = mocks.sendOffer.mock.calls[1]
    expect(activeOffer.negotiationId).not.toBe(initialOffer.negotiationId)
    await act(async () => mocks.hubHandlers.onReconnecting?.())
    await act(() => vi.advanceTimersByTimeAsync(6000))
    expect(mocks.sendOffer).toHaveBeenCalledTimes(2)

    await act(async () => mocks.hubHandlers.onReconnected?.())
    expect(mocks.sendOffer.mock.lastCall?.[0]).toEqual(activeOffer)
    expect(mocks.joinCall).toHaveBeenCalledTimes(3)

    await act(() => vi.advanceTimersByTimeAsync(8000))
    expect(mocks.sendOffer).toHaveBeenCalledTimes(6)
    expect(peer.setLocalDescription).toHaveBeenLastCalledWith({ type: 'rollback' })
    expect(onError).toHaveBeenCalledTimes(1)
    expect(result.current.connectionState).toBe('connected')
    expect(onMediaDisconnected).not.toHaveBeenCalled()
    expect(mocks.closePeer).not.toHaveBeenCalled()
    expect(mocks.releaseMedia).not.toHaveBeenCalled()
  } finally {
    unmount()
    vi.unstubAllGlobals()
    vi.useRealTimers()
  }
})

it('requests screen capture on demand and removes only the screen sender when the browser ends sharing', async () => {
  class TestStream {
    getTracks() { return [] }
  }

  const track = Object.assign(new EventTarget(), {
    kind: 'video', readyState: 'live', stop: vi.fn(),
  })
  const screen = {
    id: 'screen-stream',
    getTracks: () => [track],
    getVideoTracks: () => [track],
  }
  const capture = vi.fn(async () => screen)
  const originalDevices = Object.getOwnPropertyDescriptor(navigator, 'mediaDevices')
  Object.defineProperty(navigator, 'mediaDevices', {
    configurable: true,
    value: { getDisplayMedia: capture },
  })
  vi.stubGlobal('MediaStream', TestStream)
  const call = {
    id: 'call', callerId: 'caller', recipientId: 'recipient',
    type: 'Video', status: 'Connecting', mediaConnectionGeneration: 1,
    connectionExpiresAt: null,
  } as CallResponse
  const { result, unmount } = renderHook(() => useWebRTC({
    client: {} as ApiClient, currentUserId: call.callerId, endpointId: 'endpoint',
  }))

  try {
    await act(() => result.current.start(call))
    await act(() => result.current.startScreenShare())
    expect(capture).not.toHaveBeenCalled()

    const ready = { callId: call.id, generation: 1, senderId: call.recipientId }
    await act(async () => mocks.hubHandlers.onCallEndpointReady?.(ready))
    await act(async () => mocks.hubHandlers.onSdpAnswer?.({
      ...ready, type: 'answer', sdp: 'a=ice-ufrag:remote',
      negotiationId: mocks.sendOffer.mock.calls[0][0].negotiationId,
    }))
    await act(async () => mocks.hubHandlers.onCallUpdated?.({ ...call, status: 'Active' }))

    await act(() => result.current.startScreenShare())
    expect(capture).toHaveBeenCalledExactlyOnceWith({ video: true, audio: false })
    expect(peer.addTrack).toHaveBeenCalledExactlyOnceWith(track, screen)
    expect(result.current.localScreenStream).toBe(screen)

    await act(async () => mocks.peerHandlers.onNegotiationNeeded?.())
    expect(mocks.sendOffer.mock.lastCall?.[0].screenStreamId).toBe(screen.id)

    await act(async () => { track.dispatchEvent(new Event('ended')) })
    expect(peer.removeTrack).toHaveBeenCalledExactlyOnceWith(peer.addTrack.mock.results[0].value)
    expect(track.stop).toHaveBeenCalledTimes(1)
    expect(result.current.localScreenStream).toBeNull()
    expect(mocks.closePeer).not.toHaveBeenCalled()
    expect(mocks.releaseMedia).toHaveBeenCalledTimes(1)
  } finally {
    unmount()
    if (originalDevices) {
      Object.defineProperty(navigator, 'mediaDevices', originalDevices)
    } else {
      Reflect.deleteProperty(navigator, 'mediaDevices')
    }
    vi.unstubAllGlobals()
  }
})
