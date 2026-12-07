
import type { CallType } from '../types'

export type MediaDeviceErrorCode =
  | 'unsupported'
  | 'permission-denied'
  | 'device-not-found'
  | 'device-unavailable'
  | 'invalid-constraints'
  | 'unknown'

export class MediaDeviceError extends Error {
  readonly code: MediaDeviceErrorCode

  constructor(code: MediaDeviceErrorCode) {
    super(code)

    this.name = 'MediaDeviceError'
    this.code = code
  }
}

export function isMediaSupported(): boolean {
  return (
    typeof navigator !== 'undefined' &&
    typeof navigator.mediaDevices?.getUserMedia === 'function'
  )
}

export function normalizeMediaError(
  error: unknown,
): MediaDeviceError {
  if (error instanceof MediaDeviceError) {
    return error
  }

  if (error instanceof DOMException) {
    switch (error.name) {
      case 'NotAllowedError':
      case 'SecurityError':
        return new MediaDeviceError('permission-denied')

      case 'NotFoundError':
        return new MediaDeviceError('device-not-found')

      case 'NotReadableError':
      case 'AbortError':
        return new MediaDeviceError('device-unavailable')

      case 'OverconstrainedError':
        return new MediaDeviceError('invalid-constraints')
    }
  }

  return new MediaDeviceError('unknown')
}

export function createMediaConstraints(
  type: CallType,
): MediaStreamConstraints {
  return {
    audio: {
      echoCancellation: true,
      noiseSuppression: true,
      autoGainControl: true,
    },

    video:
      type === 'Video'
        ? {
            width: { ideal: 1280 },
            height: { ideal: 720 },
            frameRate: { ideal: 30 },
            facingMode: 'user',
          }
        : false,
  }
}

export async function acquireLocalMedia(
  type: CallType,
): Promise<MediaStream> {
  if (!isMediaSupported()) {
    throw new MediaDeviceError('unsupported')
  }

  try {
    return await navigator.mediaDevices.getUserMedia(
      createMediaConstraints(type),
    )
  } catch (error) {
    throw normalizeMediaError(error)
  }
}

export function stopMediaStream(
  stream: MediaStream | null,
): void {
  stream?.getTracks().forEach((track) => {
    track.stop()
  })
}

export function setMicrophoneEnabled(
  stream: MediaStream | null,
  enabled: boolean,
): void {
  stream?.getAudioTracks().forEach((track) => {
    if (track.readyState === 'live') {
      track.enabled = enabled
    }
  })
}

export function isMicrophoneEnabled(
  stream: MediaStream | null,
): boolean {
  return (
    stream?.getAudioTracks().some(
      (track) =>
        track.enabled &&
        track.readyState === 'live',
    ) ?? false
  )
}

export function isCameraEnabled(
  stream: MediaStream | null,
): boolean {
  return (
    stream?.getVideoTracks().some(
      (track) =>
        track.enabled &&
        track.readyState === 'live',
    ) ?? false
  )
}
