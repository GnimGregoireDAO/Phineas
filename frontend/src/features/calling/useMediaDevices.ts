
import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'

import type { CallType } from './types'

import {
  acquireLocalMedia,
  stopMediaStream,
  normalizeMediaError,
  isMicrophoneEnabled,
  isCameraEnabled,
  setMicrophoneEnabled,
} from './services/mediaDevices'

import type {
  MediaDeviceErrorCode,
} from './services/mediaDevices'

export function useMediaDevices() {
  const streamRef = useRef<MediaStream | null>(null)
  const requestVersion = useRef(0)
  const mountedRef = useRef(false)

  const [localStream, setLocalStream] =
    useState<MediaStream | null>(null)

  const [microphoneEnabled, setMicrophoneState] =
    useState(false)

  const [cameraEnabled, setCameraState] =
    useState(false)

  const [isAcquiring, setIsAcquiring] =
    useState(false)

  const [error, setError] =
    useState<MediaDeviceErrorCode | null>(null)

  // Synchronize React with the current media tracks.

  const synchronizeMediaState = useCallback(() => {
    const stream = streamRef.current

    setMicrophoneState(isMicrophoneEnabled(stream))
    setCameraState(isCameraEnabled(stream))
  }, [])

  // Release the current stream.

  const releaseMedia = useCallback(() => {
    requestVersion.current += 1

    stopMediaStream(streamRef.current)

    streamRef.current = null

    setLocalStream(null)
    setMicrophoneState(false)
    setCameraState(false)
    setIsAcquiring(false)
    setError(null)
  }, [])

  // Request microphone and camera permissions.

  const acquireMedia = useCallback(
    async (type: CallType): Promise<MediaStream | null> => {
      if (!mountedRef.current) {
        return null
      }

      const version = ++requestVersion.current

      stopMediaStream(streamRef.current)

      streamRef.current = null

      setLocalStream(null)
      setMicrophoneState(false)
      setCameraState(false)
      setError(null)
      setIsAcquiring(true)

      try {
        const stream = await acquireLocalMedia(type)

        // The request may finish after the call has ended.

        if (
          !mountedRef.current ||
          version !== requestVersion.current
        ) {
          stopMediaStream(stream)
          return null
        }

        streamRef.current = stream

        stream.getTracks().forEach((track) => {
          track.addEventListener('ended', () => {
            if (
              mountedRef.current &&
              streamRef.current === stream
            ) {
              synchronizeMediaState()
            }
          })
        })

        setLocalStream(stream)
        synchronizeMediaState()

        return stream
      } catch (exception) {
        if (
          !mountedRef.current ||
          version !== requestVersion.current
        ) {
          return null
        }

        const mediaError = normalizeMediaError(exception)

        setError(mediaError.code)

        throw mediaError
      } finally {
        if (
          mountedRef.current &&
          version === requestVersion.current
        ) {
          setIsAcquiring(false)
        }
      }
    },
    [synchronizeMediaState],
  )

  // Microphone controls.

  const toggleMicrophone = useCallback(() => {
    const stream = streamRef.current

    if (!stream) {
      return
    }

    setMicrophoneEnabled(
      stream,
      !isMicrophoneEnabled(stream),
    )

    synchronizeMediaState()
  }, [synchronizeMediaState])

  // Camera controls.

  const removeCamera = useCallback((detach: (track: MediaStreamTrack) => void) => {
    const stream = streamRef.current

    if (!stream) {
      return
    }

    for (const track of stream.getVideoTracks()) {
      track.stop()
      stream.removeTrack(track)
      detach(track)
    }

    synchronizeMediaState()
  }, [synchronizeMediaState])

  const addCamera = useCallback(async (attach: (track: MediaStreamTrack, stream: MediaStream) => void) => {
    const stream = streamRef.current
    if (!stream || !navigator.mediaDevices?.getUserMedia) {
      return
    }

    const version = requestVersion.current
    const capture = await navigator.mediaDevices.getUserMedia({ video: true, audio: false })
    const track = capture.getVideoTracks()[0]
    if (version !== requestVersion.current || stream.getVideoTracks().some((video) => video.readyState === 'live') || !track) {
      stopMediaStream(capture)
      return
    }

    try {
      stream.addTrack(track)
      attach(track, stream)
      synchronizeMediaState()
    } catch (exception) {
      stream.removeTrack(track)
      stopMediaStream(capture)
      throw exception
    }
  }, [synchronizeMediaState])

  // Cleanup when the component is unmounted.

  useEffect(() => {
    mountedRef.current = true

    return () => {
      mountedRef.current = false
      requestVersion.current += 1

      stopMediaStream(streamRef.current)

      streamRef.current = null
    }
  }, [])

  return {
    localStream,
    microphoneEnabled,
    cameraEnabled,
    isAcquiring,
    error,
    acquireMedia,
    releaseMedia,
    toggleMicrophone,
    removeCamera,
    addCamera,
  }
}
