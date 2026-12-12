import { useEffect } from 'react'

export function useCallRinging(
  kind: 'incoming' | 'outgoing' | null,
  serverTime?: string,
  expiresAt?: string,
) {
  useEffect(() => {
    if (!kind || typeof AudioContext === 'undefined') {
      return
    }

    const remaining = expiresAt && serverTime ? Date.parse(expiresAt) - Date.parse(serverTime) : Infinity
    if (remaining <= 0) {
      return
    }

    let context: AudioContext | null = null
    function play() {
      if (!context || context.state !== 'running') {
        return
      }

      const oscillator = context.createOscillator()
      const volume = context.createGain()
      const start = context.currentTime
      oscillator.frequency.value = kind === 'incoming' ? 600 : 440
      volume.gain.setValueAtTime(0.07, start)
      volume.gain.exponentialRampToValueAtTime(0.001, start + 0.5)
      oscillator.connect(volume).connect(context.destination)
      oscillator.start(start)
      oscillator.stop(start + 0.5)
    }

    function enable() {
      try {
        context ??= new AudioContext()
        void context.resume().then(play).catch(() => {})
      } catch {
        // Autoplay and device policies may prevent audio playback.
      }
    }

    enable()
    document.addEventListener('pointerdown', enable)
    document.addEventListener('keydown', enable)
    const timer = setInterval(play, 2500)
    function silence() {
      clearInterval(timer)
      document.removeEventListener('pointerdown', enable)
      document.removeEventListener('keydown', enable)
      if (context) {
        void context.close().catch(() => {})
        context = null
      }
    }
    const expiration = Number.isFinite(remaining) ? setTimeout(silence, remaining) : undefined
    return () => {
      clearTimeout(expiration)
      silence()
    }
  }, [expiresAt, kind, serverTime])
}
