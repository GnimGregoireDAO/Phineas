import { act, renderHook } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { useMediaDevices } from './useMediaDevices'

it('adds a camera to an audio call, then releases it without stopping the microphone', async () => {
  const makeTrack = () => ({ readyState: 'live', enabled: true, stop: vi.fn(), addEventListener: vi.fn() })
  const microphone = makeTrack()
  const camera = makeTrack()
  const videos: ReturnType<typeof makeTrack>[] = []
  const stream = {
    getTracks: () => [microphone, ...videos],
    getAudioTracks: () => [microphone],
    getVideoTracks: () => [...videos],
    addTrack: (track: ReturnType<typeof makeTrack>) => videos.push(track),
    removeTrack: (track: ReturnType<typeof makeTrack>) => videos.splice(videos.indexOf(track), 1),
  }
  const capture = { getVideoTracks: () => [camera], getTracks: () => [camera] }
  const request = vi.fn().mockResolvedValueOnce(stream).mockResolvedValueOnce(capture)
  const original = Object.getOwnPropertyDescriptor(navigator, 'mediaDevices')
  Object.defineProperty(navigator, 'mediaDevices', { configurable: true, value: { getUserMedia: request } })
  const { result, unmount } = renderHook(useMediaDevices)
  const addSender = vi.fn()
  const removeSender = vi.fn()

  try {
    await act(async () => { await result.current.acquireMedia('Audio') })
    expect(result.current.cameraEnabled).toBe(false)
    await act(() => result.current.addCamera(addSender))
    expect(request).toHaveBeenLastCalledWith({ video: true, audio: false })
    expect(addSender).toHaveBeenCalledExactlyOnceWith(camera, stream)
    expect(result.current.cameraEnabled).toBe(true)

    act(() => result.current.removeCamera(removeSender))
    expect(removeSender).toHaveBeenCalledExactlyOnceWith(camera)
    expect(camera.stop).toHaveBeenCalledOnce()
    expect(microphone.stop).not.toHaveBeenCalled()
    expect(result.current.cameraEnabled).toBe(false)
    expect(result.current.microphoneEnabled).toBe(true)
  } finally {
    unmount()
    if (original) Object.defineProperty(navigator, 'mediaDevices', original)
    else Reflect.deleteProperty(navigator, 'mediaDevices')
  }
  expect(microphone.stop).toHaveBeenCalledOnce()
})
