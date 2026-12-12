import { useEffect, useRef, useState } from 'react'
import type { PointerEvent } from 'react'
import { useApiClient } from '../../shared/api/useApiClient'
import { ApiError } from '../../shared/api/ApiError'
import { getConversation } from '../messaging/api'
import { callingMessages as messages } from './messages'
import type { CallResponse } from './types'
import type { useWebRTC } from './useWebRTC'
import './calling.css'

type MediaControls = ReturnType<typeof useWebRTC>

interface CallWindowProps {
  call: CallResponse | null
  userId: string
  owned: boolean
  pending: boolean
  error: unknown
  media: MediaControls
  onAccept: () => void
  onDecline: () => void
  onCancel: () => void
  onEnd: () => void
  onDismiss: () => void
  onError: (error: unknown) => void
}

function usePlaybackStream<T extends HTMLMediaElement>(stream: MediaStream) {
  const ref = useRef<T>(null)
  useEffect(() => {
    const element = ref.current
    if (element) {
      element.srcObject = stream
      return () => { element.srcObject = null }
    }
  }, [stream])
  return ref
}

function CallAudio({ stream }: { stream: MediaStream }) {
  const audio = usePlaybackStream<HTMLAudioElement>(stream)
  return <audio ref={audio} autoPlay />
}

function StreamVideo({ stream, label }: {
  stream: MediaStream
  label: string
}) {
  const video = usePlaybackStream<HTMLVideoElement>(stream)
  return (
    <figure>
      <video ref={video} aria-label={label} autoPlay playsInline muted />
      <figcaption>{label}</figcaption>
    </figure>
  )
}

function useDuration(call: CallResponse | null) {
  const [sample, setSample] = useState<{ at: string; extra: number } | null>(null)
  const serverTime = call?.serverTime
  const connectedAt = call?.connectedAt
  const running = call?.status === 'Active' || call?.status === 'Reconnecting'
  useEffect(() => {
    if (!connectedAt || !running) {
      return
    }
    const received = performance.now()
    const timer = setInterval(() => {
      if (serverTime) {
        setSample({ at: serverTime, extra: Math.floor((performance.now() - received) / 1000) })
      }
    }, 1000)
    return () => clearInterval(timer)
  }, [connectedAt, running, serverTime])
  if (!connectedAt || !serverTime) {
    return null
  }
  const extra = sample?.at === serverTime ? sample.extra : 0
  const seconds = running
    ? Math.max(0, Math.floor((Date.parse(serverTime) - Date.parse(connectedAt)) / 1000) + extra)
    : call.durationSeconds ?? 0
  return [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60]
    .map((number) => String(number).padStart(2, '0')).join(':')
}

export function CallWindow({
  call, userId, owned, pending, error, media, onAccept, onDecline, onCancel, onEnd, onDismiss, onError,
}: CallWindowProps) {
  const client = useApiClient()
  const [displayName, setDisplayName] = useState<string | null>(null)
  const [minimized, setMinimized] = useState(false)
  const [expanded, setExpanded] = useState(false)
  const [view, setView] = useState<'video' | 'screen' | null>(null)
  const [position, setPosition] = useState<{ x: number; y: number } | null>(null)
  const drag = useRef<{ x: number; y: number } | null>(null)
  const panel = useRef<HTMLElement>(null)
  const conversationId = call?.conversationId
  const duration = useDuration(call)

  useEffect(() => {
    if (!conversationId) {
      return
    }
    const controller = new AbortController()
    void getConversation(client, conversationId, controller.signal).then((conversation) => {
      if (!controller.signal.aborted) {
        setDisplayName(conversation.recipientDisplayName)
      }
    }).catch(() => {})
    return () => controller.abort()
  }, [client, conversationId])

  function move(event: PointerEvent<HTMLButtonElement>) {
    if (!drag.current || !panel.current) {
      return
    }
    const bounds = panel.current.getBoundingClientRect()
    const x = Math.min(Math.max(0, event.clientX - drag.current.x), Math.max(0, window.innerWidth - bounds.width))
    const y = Math.min(Math.max(0, event.clientY - drag.current.y), Math.max(0, window.innerHeight - bounds.height))
    setPosition({ x, y })
  }

  const errorText = error instanceof ApiError ? error.detail || messages.failed : messages.failed
  if (!call) {
    return error ? <aside className="calling-window" role="alert">
      {errorText} <button type="button" onClick={onDismiss}>{messages.dismiss}</button>
    </aside> : null
  }

  const ringing = call.status === 'Ringing'
  const incoming = ringing && call.recipientId === userId
  const inProgress = call.status === 'Connecting' || call.status === 'Active' || call.status === 'Reconnecting'
  const isExpanded = inProgress && expanded && !minimized
  const hasScreen = Boolean(media.remoteScreenStream || media.localScreenStream)
  const visibleView = hasScreen && view !== 'video' ? 'screen' : 'video'
  return (
    <aside
      ref={panel}
      className={isExpanded ? 'calling-window calling-window--expanded' : 'calling-window'}
      aria-label={messages.title}
      style={position && !isExpanded ? { left: position.x, top: position.y, right: 'auto', bottom: 'auto' } : undefined}
    >
      <header className="calling-header">
        <div>
          <strong>{displayName ?? messages.title}</strong>
          <div>{messages.type[call.type]}</div>
          <div role="status">
            {incoming ? messages.incoming : ringing ? messages.outgoing : messages.status[call.status]}
            {duration && <> · <time>{duration}</time></>}
          </div>
        </div>
        {inProgress && <>
          {!isExpanded && <button
            type="button"
            className="calling-move"
            title={messages.move}
            aria-label={messages.move}
            onPointerDown={(event) => {
              const box = panel.current?.getBoundingClientRect()
              if (box) {
                drag.current = { x: event.clientX - box.left, y: event.clientY - box.top }
                event.currentTarget.setPointerCapture(event.pointerId)
              }
            }}
            onPointerMove={move}
            onLostPointerCapture={() => { drag.current = null }}
            onKeyDown={(event) => {
              const box = panel.current?.getBoundingClientRect()
              if (!box || !['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(event.key)) {
                return
              }
              event.preventDefault()
              const x = box.left + (event.key === 'ArrowLeft' ? -16 : event.key === 'ArrowRight' ? 16 : 0)
              const y = box.top + (event.key === 'ArrowUp' ? -16 : event.key === 'ArrowDown' ? 16 : 0)
              setPosition({
                x: Math.max(0, Math.min(x, window.innerWidth - box.width)),
                y: Math.max(0, Math.min(y, window.innerHeight - box.height)),
              })
            }}
          >↔</button>}
          {!minimized && <button type="button" onClick={() => setExpanded(!expanded)}>
            {isExpanded ? messages.normalSize : messages.expand}
          </button>}
          <button type="button" aria-expanded={!minimized} onClick={() => setMinimized(!minimized)}>
            {minimized ? messages.restore : messages.minimize}
          </button>
        </>}
      </header>

      {media.remoteStream && <CallAudio stream={media.remoteStream} />}
      {inProgress && !minimized && <div className="calling-view" role="group" aria-label={messages.view}>
        <button type="button" aria-pressed={visibleView === 'video'} onClick={() => setView('video')}>
          {messages.videoView}
        </button>
        <button type="button" aria-pressed={visibleView === 'screen'} disabled={!hasScreen} onClick={() => setView('screen')}>
          {messages.screenView}
        </button>
      </div>}
      <div className="calling-media" hidden={minimized}>
        {visibleView === 'video' ? <>
          {media.remoteStream && <StreamVideo stream={media.remoteStream} label={messages.remoteVideo} />}
          {media.localStream && media.cameraEnabled && <StreamVideo stream={media.localStream} label={messages.localVideo} />}
        </> : <>
          {media.remoteScreenStream && <StreamVideo stream={media.remoteScreenStream} label={messages.remoteScreen} />}
          {media.localScreenStream && <StreamVideo stream={media.localScreenStream} label={messages.localScreen} />}
        </>}
      </div>

      {error != null && <p role="alert">{errorText}</p>}
      {inProgress && media.signalingState !== 'connected' && (
        <p role="status">{messages.signaling}{' '}
          {media.signalingState === 'disconnected' && <button type="button" onClick={media.reconnectSignaling}>{messages.recover}</button>}
        </p>
      )}

      <div className="calling-controls">
        {incoming && <>
          <button type="button" className="calling-button--primary" disabled={pending} onClick={onAccept}>{messages.accept}</button>
          <button type="button" disabled={pending} onClick={onDecline}>{messages.decline}</button>
        </>}
        {ringing && !incoming && owned && <button type="button" disabled={pending} onClick={onCancel}>{messages.cancel}</button>}
        {inProgress && owned && <>
          <button type="button" disabled={!media.localStream} onClick={media.toggleMicrophone}>
            {media.microphoneEnabled ? messages.mute : messages.unmute}
          </button>
          <button type="button" disabled={!media.localStream} onClick={() => void media.toggleCamera().catch(onError)}>
            {media.cameraEnabled ? messages.cameraOff : messages.cameraOn}
          </button>
          {call.status === 'Active' && <button type="button" onClick={media.localScreenStream
            ? media.stopScreenShare
            : () => { void media.startScreenShare().catch(onError) }}>
            {media.localScreenStream ? messages.stopSharing : messages.share}
          </button>}
          <button type="button" className="calling-button--danger" disabled={pending} onClick={onEnd}>{messages.end}</button>
        </>}
        {!ringing && !inProgress && <button type="button" onClick={onDismiss}>{messages.dismiss}</button>}
      </div>
    </aside>
  )
}
