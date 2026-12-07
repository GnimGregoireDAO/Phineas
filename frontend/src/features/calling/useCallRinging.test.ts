import { act, renderHook } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { useCallRinging } from './useCallRinging'

it('stops the local ringing tone when the server ringing deadline elapses', async () => {
  vi.useFakeTimers()
  const start = vi.fn()
  const close = vi.fn(async () => {})
  const gain = {
    gain: { setValueAtTime: vi.fn(), exponentialRampToValueAtTime: vi.fn() },
    connect: vi.fn(),
  }
  vi.stubGlobal('AudioContext', class {
    state = 'running'
    currentTime = 0
    destination = {}
    resume = async () => {}
    close = close
    createOscillator() {
      return { frequency: { value: 0 }, connect: () => gain, start, stop: vi.fn() }
    }
    createGain() { return gain }
  })
  const view = renderHook(() => useCallRinging(
    'incoming', '2026-12-07T10:00:00Z', '2026-12-07T10:00:03Z',
  ))

  try {
    await act(() => vi.advanceTimersByTimeAsync(3000))
    expect(start).toHaveBeenCalledTimes(2)
    expect(close).toHaveBeenCalledTimes(1)
    await act(() => vi.advanceTimersByTimeAsync(5000))
    expect(start).toHaveBeenCalledTimes(2)
  } finally {
    view.unmount()
    vi.unstubAllGlobals()
    vi.useRealTimers()
  }
})
