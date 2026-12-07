
import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'
import { PerfectNegotiation } from './services/perfectNegotiation'

import {
  createLocalCallDeadline,
  hasCallDeadlineExpired,
} from './services/callDeadline'

import type { ApiClient } from '../../shared/api/useApiClient'

import { useMediaDevices } from './useMediaDevices'
import { useCallingHub } from './useCallingHub'
import { confirmMediaConnection } from './api'

import {
  createPeerConnection,
  DEFAULT_ICE_SERVERS,
  closePeerConnection,
  attachLocalStream,
  attachRemoteTrack,
} from './services/peerConnection'

import {
  IceCandidateBuffer,
  toIceCandidateInit,
  getIceUsernameFragments,
  getCandidateUsernameFragment,
} from './services/iceCandidateBuffer'

import type {
  CallResponse,
  CallSignalingInput,
  CallEndpointReadyEvent,
  IceCandidateInput,
  IceCandidateEvent,
  SdpOfferEvent,
  SdpAnswerEvent,
  IncomingCallEvent,
  CallUpdatedEvent,
  MissedCallEvent,
  MissedCallReadEvent,
} from './types'

interface UseWebRTCOptions {
  client: ApiClient
  currentUserId: string
  endpointId: string
  activeCallId?: string | null
  iceServers?: RTCIceServer[]
  getTurnCredentials?: (
    input: CallSignalingInput,
    signal: AbortSignal,
  ) => Promise<import('./api').TurnCredentials | undefined>

  onIncomingCall?: (event: IncomingCallEvent) => void
  onCallUpdated?: (event: CallUpdatedEvent) => void
  onMissedCall?: (event: MissedCallEvent) => void
  onMissedCallRead?: (event: MissedCallReadEvent) => void

  onMediaConnected?: (call: CallResponse) => void
  onMediaDisconnected?: (callId: string) => void
  onError?: (error: unknown) => void
  onSignalingConnected?: () => void
}

interface WebRTCSession {
  input: CallSignalingInput
  remoteUserId: string
  isCaller: boolean

  peer: RTCPeerConnection | null
  remoteStream: MediaStream
  localScreen: { stream: MediaStream; sender: RTCRtpSender } | null
  remoteScreenStreamId: string | null
  pendingScreenStream: MediaStream | null
  capturePending: boolean
  captureVersion: number
  callActive: boolean
  iceBuffer: IceCandidateBuffer

  outgoingCandidates: IceCandidateInput[]
  sentCandidates: IceCandidateInput[]

  joined: boolean
  remoteReady: boolean
  readyAcknowledged: boolean
  turnTimer: ReturnType<typeof setTimeout> | null
  offerTimer: ReturnType<typeof setInterval> | null
  offerRetryPending: boolean
  offerRecoveryExhausted: boolean
  signalingEpoch: number
  descriptionSent: boolean
  mediaConfirmed: boolean

  queue: Promise<void>
  abortController: AbortController
  readyTimer: ReturnType<typeof setInterval> | null

  negotiation: PerfectNegotiation | null

  deadline: number | null

  initialNegotiationCompleted: boolean

  negotiationRequested: boolean

  readyAttemptPending: boolean
}

export function useWebRTC(options: UseWebRTCOptions) {
  const optionsRef = useRef(options)

  const sessionRef = useRef<WebRTCSession | null>(null)

  const media = useMediaDevices()

  const {
    acquireMedia,
    releaseMedia,
  } = media

  const [remoteStream, setRemoteStream] =
    useState<MediaStream | null>(null)

  const [localScreenStream, setLocalScreenStream] = useState<MediaStream | null>(null)
  const [remoteScreenStream, setRemoteScreenStream] = useState<MediaStream | null>(null)

  const [connectionState, setConnectionState] =
    useState<RTCPeerConnectionState>('new')

  useEffect(() => {
    optionsRef.current = options
  }, [options])

  // Session identity

  const isCurrent = useCallback(
    (session: WebRTCSession): boolean => {
      return (
        sessionRef.current === session &&
        !session.abortController.signal.aborted
      )
    },
    [],
  )

  // Serialize asynchronous signaling operations.

  const enqueue = useCallback(
    (
      session: WebRTCSession,
      operation: () => Promise<void>,
    ): Promise<void> => {
      const next = session.queue.then(async () => {
        if (isCurrent(session)) {
          await operation()
        }
      })

      session.queue = next.catch((error: unknown) => {
        if (isCurrent(session)) {
          optionsRef.current.onError?.(error)
        }
      })

      return session.queue
    },
    [isCurrent],
  )

  // Validate incoming signaling events.

  const getEventSession = useCallback(
    (
      event: CallEndpointReadyEvent,
    ): WebRTCSession | null => {
      const session = sessionRef.current

      if (
        !session ||
        !isCurrent(session) ||
        event.callId !== session.input.callId ||
        event.generation !== session.input.generation ||
        event.senderId !== session.remoteUserId
      ) {
        return null
      }

      return session
    },
    [isCurrent],
  )

  // SignalR handlers are delegated through a ref.

  const signalingHandlers = useRef<{
    callUpdated?: (event: CallUpdatedEvent) => void
    ready?: (event: CallEndpointReadyEvent) => void
    offer?: (event: SdpOfferEvent) => void
    answer?: (event: SdpAnswerEvent) => void
    ice?: (event: IceCandidateEvent) => void
    connected?: () => void
    disconnected?: () => void
  }>({})

  const hub = useCallingHub({
    onIncomingCall: (event) => {
      optionsRef.current.onIncomingCall?.(event)
    },

    onCallUpdated: (event) => {
      signalingHandlers.current.callUpdated?.(event)
      optionsRef.current.onCallUpdated?.(event)
    },

    onMissedCall: (event) => {
      optionsRef.current.onMissedCall?.(event)
    },

    onMissedCallRead: (event) => {
      optionsRef.current.onMissedCallRead?.(event)
    },

    onCallEndpointReady: (event) => {
      signalingHandlers.current.ready?.(event)
    },

    onSdpOffer: (event) => {
      signalingHandlers.current.offer?.(event)
    },

    onSdpAnswer: (event) => {
      signalingHandlers.current.answer?.(event)
    },

    onIceCandidate: (event) => {
      signalingHandlers.current.ice?.(event)
    },

    onConnected: () => {
      signalingHandlers.current.connected?.()
    },

    onReconnected: () => {
      signalingHandlers.current.connected?.()
    },

    onReconnecting: () => {
      signalingHandlers.current.disconnected?.()
    },

    onDisconnected: () => {
      signalingHandlers.current.disconnected?.()
    },
  })

  const {
    joinCall,
    leaveCall,
    sendOffer,
    sendAnswer,
    sendIceCandidate,
  } = hub

  // Stop readiness announcements.

  const stopReadyTimer = useCallback(
    (session: WebRTCSession) => {
      if (session.readyTimer !== null) {
        clearInterval(session.readyTimer)
        session.readyTimer = null
      }
    },
    [],
  )

  // Release WebRTC resources.

  const disposeSession = useCallback(() => {
    const session = sessionRef.current

    sessionRef.current = null

    if (!session) {
      return
    }
    session.negotiation?.dispose()
    session.negotiation = null
    session.abortController.abort()
    session.captureVersion++
    session.pendingScreenStream?.getTracks().forEach((track) => track.stop())
    session.pendingScreenStream = null
    session.localScreen?.stream.getTracks().forEach((track) => track.stop())
    session.localScreen = null

    stopReadyTimer(session)
    if (session.turnTimer !== null) {
      clearTimeout(session.turnTimer)
    }
    if (session.offerTimer !== null) {
      clearInterval(session.offerTimer)
    }

    session.iceBuffer.clear()
    session.outgoingCandidates = []
    session.sentCandidates = []

    closePeerConnection(session.peer)

    session.remoteStream.getTracks().forEach((track) => {
      track.stop()
    })
  }, [stopReadyTimer])

  const stop = useCallback(async (): Promise<void> => {
    disposeSession()

    releaseMedia()

    setRemoteStream(null)
    setLocalScreenStream(null)
    setRemoteScreenStream(null)
    setConnectionState('closed')

    await leaveCall().catch(() => {
      // The signaling connection may be unavailable.
    })
  }, [disposeSession, releaseMedia, leaveCall])

  const stopScreenShare = useCallback(() => {
    const session = sessionRef.current
    if (!session) {
      return
    }

    session.captureVersion++
    session.pendingScreenStream?.getTracks().forEach((track) => track.stop())
    session.pendingScreenStream = null
    const screen = session.localScreen
    if (!screen) {
      return
    }

    screen.stream.getTracks().forEach((track) => track.stop())
    setLocalScreenStream(null)
    void enqueue(session, async () => {
      if (session.localScreen === screen) {
        session.localScreen = null
        session.offerRecoveryExhausted = false
        session.peer?.removeTrack(screen.sender)
      }
    })
  }, [enqueue])

  const startScreenShare = useCallback(async (): Promise<void> => {
    const session = sessionRef.current
    if (!session?.peer || session.localScreen || session.capturePending) {
      return
    }

    const canShare = () => {
      const { activeCallId } = optionsRef.current
      return activeCallId === undefined ? session.callActive : activeCallId === session.input.callId
    }
    if (!canShare()) {
      return
    }

    if (!navigator.mediaDevices?.getDisplayMedia) {
      throw new Error('Screen sharing is unavailable.')
    }

    const version = ++session.captureVersion
    session.capturePending = true

    try {
      // Invoke the permission prompt directly from the user action.
      const stream = await navigator.mediaDevices.getDisplayMedia({ video: true, audio: false })
      if (!isCurrent(session) || !canShare() || session.captureVersion !== version) {
        stream.getTracks().forEach((track) => track.stop())
        return
      }

      session.pendingScreenStream = stream
      const track = stream.getVideoTracks()[0]
      let attached = false

      await enqueue(session, async () => {
        if (
          canShare() &&
          session.captureVersion === version &&
          track?.readyState === 'live' &&
          session.peer
        ) {
          const sender = session.peer.addTrack(track, stream)
          session.localScreen = { stream, sender }
          session.pendingScreenStream = null
          session.offerRecoveryExhausted = false
          attached = true
          track.addEventListener('ended', () => {
            if (isCurrent(session) && session.localScreen?.stream === stream) {
              stopScreenShare()
            }
          }, { once: true })
          setLocalScreenStream(stream)
        }
      })

      if (!attached && session.pendingScreenStream === stream) {
        session.pendingScreenStream = null
        stream.getTracks().forEach((unusedTrack) => unusedTrack.stop())
      }
    } finally {
      session.capturePending = false
    }
  }, [enqueue, isCurrent, stopScreenShare])

  const handleCallUpdated = useCallback((event: CallUpdatedEvent) => {
    const session = sessionRef.current
    if (!session || event.id !== session.input.callId) {
      return
    }

    if (event.mediaConnectionGeneration < session.input.generation) {
      return
    }

    if (event.mediaConnectionGeneration === session.input.generation && event.status === 'Active') {
      session.callActive = true
    } else if (event.mediaConnectionGeneration > session.input.generation || event.endedAt) {
      session.callActive = false
      stopScreenShare()
      setRemoteScreenStream(null)
    }
  }, [stopScreenShare])

  // Send ICE only after the local SDP has been sent.

  const flushOutgoingCandidates = useCallback(
    async (session: WebRTCSession, replay = false) => {
      if (!session.joined || !session.descriptionSent) {
        return
      }

      const fragments = getIceUsernameFragments(
        session.peer?.localDescription?.sdp ?? '',
      )
      const matchesDescription = (candidate: IceCandidateInput) => {
        const fragment = getCandidateUsernameFragment(candidate)
        return !fragment || fragments.has(fragment)
      }

      session.sentCandidates = session.sentCandidates.filter(matchesDescription)
      session.outgoingCandidates = session.outgoingCandidates.filter(matchesDescription)

      if (replay) {
        for (const candidate of session.sentCandidates) {
          if (!isCurrent(session) || !session.joined) {
            return
          }
          await sendIceCandidate(candidate)
        }
      }

      while (
        isCurrent(session) &&
        session.joined &&
        session.outgoingCandidates.length > 0
      ) {
        const candidate = session.outgoingCandidates[0]
        await sendIceCandidate(candidate)
        session.outgoingCandidates.shift()

        if (session.sentCandidates.length >= 256) {
          session.sentCandidates.shift()
        }
        session.sentCandidates.push(candidate)
      }
    },
    [isCurrent, sendIceCandidate],
  )

  const maybeCreateOffer = useCallback(
    async (session: WebRTCSession) => {
      const peer = session.peer
      const negotiation = session.negotiation

      if (
        !isCurrent(session) ||
        !peer ||
        !negotiation ||
        !session.joined ||
        !session.remoteReady ||
        session.offerRecoveryExhausted ||
        peer.signalingState !== 'stable'
      ) {
        return
      }

      if (!session.initialNegotiationCompleted) {
        if (!session.isCaller) {
          return
        }

        if (hasCallDeadlineExpired(session.deadline)) {
          return
        }
      } else if (!session.negotiationRequested) {
        return
      }

      session.negotiationRequested = false
      session.descriptionSent = false

      try {
        const negotiated =
          await negotiation.negotiate()

        if (!negotiated) {
          session.negotiationRequested = true
        }
      } catch (error) {
        session.negotiationRequested = true
        throw error
      }
    },
    [isCurrent],
  )

  const retryOffer = useCallback(async (session: WebRTCSession) => {
    const expired =
      !session.initialNegotiationCompleted &&
      hasCallDeadlineExpired(session.deadline)

    if (!session.joined && !expired) {
      return
    }

    if (await session.negotiation?.retryOffer(expired)) {
      session.descriptionSent = Boolean(session.peer?.currentLocalDescription)
      session.negotiationRequested = false
      session.offerRecoveryExhausted = true
      optionsRef.current.onError?.(new Error('SDP offer recovery exhausted.'))
    }
  }, [])

  // Announce endpoint readiness.

  const announceReady = useCallback(
    async (session: WebRTCSession) => {
      if (!isCurrent(session) || !session.peer) {
        return
      }

      const epoch = session.signalingEpoch
      await joinCall(session.input)

      if (!isCurrent(session) || epoch !== session.signalingEpoch) {
        return
      }

      session.joined = true

      await maybeCreateOffer(session)
    },
    [isCurrent, joinCall, maybeCreateOffer],
  )

  // Receive readiness announcements.

  const handleReady = useCallback(
    (event: CallEndpointReadyEvent) => {
      const session = getEventSession(event)

      if (!session) {
        return
      }

      void enqueue(session, async () => {
        session.remoteReady = true

        // Acknowledge readiness once to avoid a loop.
        if (!session.readyAcknowledged && session.peer) {
          await announceReady(session)

          session.readyAcknowledged = true
        }

        await maybeCreateOffer(session)
      })
    },
    [
      getEventSession,
      enqueue,
      announceReady,
      maybeCreateOffer,
    ],
  )

  const handleDescription = useCallback(
    (event: SdpOfferEvent | SdpAnswerEvent) => {
      const session = getEventSession(event)

      if (!session) {
        return
      }

      void enqueue(session, async () => {
        const peer = session.peer
        const negotiation = session.negotiation

        if (
          !peer ||
          !negotiation
        ) {
          return
        }

        const previousFragments = getIceUsernameFragments(
          peer.remoteDescription?.sdp ?? '',
        )

        const result =
          await negotiation.receiveDescription({
            type: event.type,
            sdp: event.sdp,
            negotiationId: event.negotiationId,
          })

        if (!isCurrent(session)) {
          return
        }

        if (
          result === 'ignored' &&
          event.type === 'offer'
        ) {
          const ignoredFragments =
            getIceUsernameFragments(event.sdp)

          const acceptedFragments =
            getIceUsernameFragments(
              peer.remoteDescription?.sdp ?? '',
            )

          for (const fragment of acceptedFragments) {
            ignoredFragments.delete(fragment)
          }

          session.iceBuffer.discardFragments(ignoredFragments)

          return
        }

        if (result !== 'applied') {
          return
        }

        const screenStreamId = event.screenStreamId ?? null
        if (session.remoteScreenStreamId !== screenStreamId) {
          session.remoteScreenStreamId = screenStreamId
          setRemoteScreenStream(null)
        }

        const acceptedFragments =
          getIceUsernameFragments(
            peer.remoteDescription?.sdp ?? '',
          )

        for (const fragment of acceptedFragments) {
          previousFragments.delete(fragment)
        }

        session.iceBuffer.discardFragments(previousFragments)
        session.iceBuffer.acceptFragments(acceptedFragments)
        session.offerRecoveryExhausted = false

        const wasInitial =
          !session.initialNegotiationCompleted

        session.initialNegotiationCompleted = true

        if (wasInitial) {
          session.negotiationRequested = false
        }

        await session.iceBuffer.flush(peer)

        await maybeCreateOffer(session)
      })
    },
    [
      getEventSession,
      enqueue,
      isCurrent,
      maybeCreateOffer,
    ],
  )

  const handleOffer = useCallback(
    (event: SdpOfferEvent) => {
      handleDescription(event)
    },
    [handleDescription],
  )

  const handleAnswer = useCallback(
    (event: SdpAnswerEvent) => {
      handleDescription(event)
    },
    [handleDescription],
  )

  // Receive remote ICE candidates.

  const handleIce = useCallback(
    (event: IceCandidateEvent) => {
      const session = getEventSession(event)

      if (!session) {
        return
      }

      void enqueue(session, async () => {
        const candidate = toIceCandidateInit(event)
        const fragment =
          getCandidateUsernameFragment(candidate)

        if (
          !fragment &&
          session.negotiation?.isIgnoringOffer
        ) {
          return
        }

        if (!session.peer) {
          session.iceBuffer.enqueue(candidate)
          return
        }

        await session.iceBuffer.add(
          session.peer,
          candidate,
        )
      })
    },
    [getEventSession, enqueue],
  )

  // Confirm the media connection with the backend.

  const confirmConnected = useCallback(
    async (session: WebRTCSession) => {
      if (
        !isCurrent(session) ||
        session.mediaConfirmed ||
        session.peer?.connectionState !== 'connected'
      ) {
        return
      }

      const call = await confirmMediaConnection(
        optionsRef.current.client,
        session.input.callId,
        {
          endpointId: session.input.endpointId,
          generation: session.input.generation,
        },
        session.abortController.signal,
      )

      if (!isCurrent(session)) {
        return
      }

      session.mediaConfirmed = true
      if (call.status === 'Active') {
        session.callActive = true
      }
      stopReadyTimer(session)

      optionsRef.current.onMediaConnected?.(call)
    },
    [isCurrent, stopReadyTimer],
  )

  // Prepare a WebRTC session after call acceptance.

  const start = useCallback(
    async (call: CallResponse): Promise<void> => {
      const current = optionsRef.current

      if (
        call.status !== 'Connecting' &&
        call.status !== 'Reconnecting'
      ) {
        throw new Error('Invalid call status.')
      }

      if (
        current.currentUserId !== call.callerId &&
        current.currentUserId !== call.recipientId
      ) {
        throw new Error('Invalid call participant.')
      }

      if (call.mediaConnectionGeneration <= 0) {
        throw new Error('Invalid media generation.')
      }

      const existing = sessionRef.current

      if (
        existing?.input.callId === call.id &&
        existing.input.generation ===
          call.mediaConnectionGeneration
      ) {
        return
      }

      disposeSession()
      releaseMedia()

      const isCaller =
        current.currentUserId === call.callerId

      const session: WebRTCSession = {
        input: {
          callId: call.id,
          endpointId: current.endpointId,
          generation: call.mediaConnectionGeneration,
        },

        remoteUserId: isCaller
          ? call.recipientId
          : call.callerId,

        isCaller,

        peer: null,
        remoteStream: new MediaStream(),
        localScreen: null,
        remoteScreenStreamId: null,
        pendingScreenStream: null,
        capturePending: false,
        captureVersion: 0,
        callActive: false,
        iceBuffer: new IceCandidateBuffer(),

        outgoingCandidates: [],
        sentCandidates: [],

        joined: false,
        remoteReady: false,
        readyAcknowledged: false,
        turnTimer: null,
        offerTimer: null,
        offerRetryPending: false,
        offerRecoveryExhausted: false,
        signalingEpoch: 0,
        descriptionSent: false,
        mediaConfirmed: false,

        queue: Promise.resolve(),
        abortController: new AbortController(),
        readyTimer: null,
        negotiation: null,

        deadline: createLocalCallDeadline(call),

        initialNegotiationCompleted: false,

        negotiationRequested: false,

        readyAttemptPending: false,
      }

      sessionRef.current = session

      setRemoteStream(session.remoteStream)
      setLocalScreenStream(null)
      setRemoteScreenStream(null)
      setConnectionState('new')

      try {
        const localStream = await acquireMedia(call.type)

        if (!localStream || !isCurrent(session)) {
          return
        }

        const getTurnCredentials = current.getTurnCredentials
        const initialTurn = await getTurnCredentials?.(session.input, session.abortController.signal)
          .catch(() => undefined)
        if (!isCurrent(session)) {
          return
        }

        const baseIceServers = current.iceServers ?? DEFAULT_ICE_SERVERS
        const peer = createPeerConnection({
          iceServers: initialTurn ? [...baseIceServers, initialTurn] : baseIceServers,

          onIceCandidate: (candidate) => {
            if (!isCurrent(session)) {
              return
            }

            void enqueue(session, async () => {
              if (session.outgoingCandidates.length >= 256) {
                optionsRef.current.onError?.(
                  new Error('Outgoing ICE buffer is full.'),
                )
                return
              }

              session.outgoingCandidates.push({
                ...session.input,
                candidate: candidate.candidate,
                sdpMid: candidate.sdpMid,
                sdpMLineIndex: candidate.sdpMLineIndex,
                usernameFragment: candidate.usernameFragment,
              })

              await flushOutgoingCandidates(session)
            })
          },

          onTrack: (event) => {
            if (!isCurrent(session)) {
              return
            }

            void enqueue(session, async () => {
              const screen = event.streams.find(
                (stream) => stream.id === session.remoteScreenStreamId,
              )
              if (screen && event.track.kind === 'video') {
                setRemoteScreenStream(screen)
              } else {
                attachRemoteTrack(session.remoteStream, event.track)
                for (const stream of event.streams) {
                  stream.addEventListener('removetrack', ({ track }) => {
                    if (track === event.track && !event.streams.some((source) => source.getTracks().includes(track))) {
                      session.remoteStream.removeTrack(track)
                    }
                  }, { signal: session.abortController.signal })
                }
              }
            })
          },

          onConnectionStateChange: (state) => {
            if (!isCurrent(session)) {
              return
            }

            setConnectionState(state)

            if (state === 'connected') {
              void enqueue(session, async () => {
                await confirmConnected(session)
              })
            }

            if (
              state === 'disconnected' ||
              state === 'failed'
            ) {
              optionsRef.current.onMediaDisconnected?.(
                session.input.callId,
              )
            }
          },

          onNegotiationNeeded: () => {
            if (!isCurrent(session)) {
              return
            }

            if (!session.initialNegotiationCompleted) {
              return
            }

            if (session.negotiationRequested) {
              return
            }

            session.negotiationRequested = true

            void enqueue(session, async () => {
              await maybeCreateOffer(session)
            })
          },
        })

        session.peer = peer

        function scheduleTurnRefresh(expiresAt: string) {
          const delay = Math.max(5_000, Date.parse(expiresAt) - Date.now() - 60_000)
          session.turnTimer = setTimeout(async () => {
            try {
              const renewed = await getTurnCredentials?.(session.input, session.abortController.signal)
              if (renewed && isCurrent(session)) {
                peer.setConfiguration({
                  ...peer.getConfiguration(),
                  iceServers: [...baseIceServers, renewed],
                })
                scheduleTurnRefresh(renewed.expiresAt)
              }
            } catch {
              if (isCurrent(session)) {
                scheduleTurnRefresh(expiresAt)
              }
            }
          }, delay)
        }

        if (initialTurn) {
          scheduleTurnRefresh(initialTurn.expiresAt)
        }

        session.negotiation = new PerfectNegotiation({
          connection: peer,
          polite: !session.isCaller,
          getScreenStreamId: () => session.localScreen?.stream.id ?? null,
          sendDescription: async (description) => {
            if (!isCurrent(session) || !session.joined) {
              return
            }

            const epoch = session.signalingEpoch
            const isCurrentDescription =
              peer.localDescription?.type === description.type

            if (isCurrentDescription) {
              session.descriptionSent = false
            }

            try {
              const send = description.type === 'offer' ? sendOffer : sendAnswer
              await send({
                ...session.input,
                sdp: description.sdp,
                negotiationId: description.negotiationId,
                screenStreamId: description.screenStreamId,
              })

              if (
                isCurrent(session) &&
                epoch === session.signalingEpoch &&
                isCurrentDescription
              ) {
                session.descriptionSent = true
                await flushOutgoingCandidates(session, true)
              }
            } catch (error) {
              if (isCurrent(session) && session.joined) {
                optionsRef.current.onError?.(error)
              }
            }
          },
        })

        session.offerTimer = setInterval(() => {
          if (
            !session.negotiation?.hasPendingOffer ||
            session.offerRetryPending
          ) {
            return
          }

          session.offerRetryPending = true
          void enqueue(session, () => retryOffer(session)).finally(() => {
            session.offerRetryPending = false
          })
        }, 2000)

        attachLocalStream(peer, localStream)

        // Retry readiness while the initial negotiation
        // has not completed.

        session.readyTimer = setInterval(() => {
          if (!isCurrent(session)) {
            return
          }

          if (hasCallDeadlineExpired(session.deadline)) {
            stopReadyTimer(session)
            return
          }

          if (session.readyAttemptPending) {
            return
          }

          session.readyAttemptPending = true

          void enqueue(session, async () => {
            if (hasCallDeadlineExpired(session.deadline)) {
              return
            }

            if (session.peer?.connectionState === 'connected') {
              await confirmConnected(session)
              return
            }

            await announceReady(session)

            await flushOutgoingCandidates(session)
          }).finally(() => {
            session.readyAttemptPending = false
          })
        }, 2000)

        await enqueue(session, async () => {
          await announceReady(session)
        })
      } catch (error) {
        if (!isCurrent(session)) {
          return
        }

        await stop()

        optionsRef.current.onError?.(error)

        throw error
      }
    },
    [
      disposeSession,
      releaseMedia,
      acquireMedia,
      isCurrent,
      enqueue,
      flushOutgoingCandidates,
      stopReadyTimer,
      confirmConnected,
      announceReady,
      maybeCreateOffer,
      retryOffer,
      sendOffer,
      sendAnswer,
      stop,
    ],
  )

  // Rejoin the signaling group after reconnection.

  const handleSignalingConnected = useCallback(() => {
    const session = sessionRef.current

    optionsRef.current.onSignalingConnected?.()

    if (!session?.peer) {
      return
    }

    void enqueue(session, async () => {
      const hadPendingOffer = session.negotiation?.hasPendingOffer
      await announceReady(session)

      if (hadPendingOffer) {
        await retryOffer(session)
      }

      await flushOutgoingCandidates(session)

      await confirmConnected(session)
    })
  }, [
    enqueue,
    announceReady,
    retryOffer,
    flushOutgoingCandidates,
    confirmConnected,
  ])

  const handleSignalingDisconnected = useCallback(() => {
    const session = sessionRef.current

    if (session) {
      session.signalingEpoch++
      session.joined = false
      session.readyAcknowledged = false
    }

    // Keep working WebRTC media alive.
  }, [])

  useEffect(() => {
    signalingHandlers.current = {
      callUpdated: handleCallUpdated,
      ready: handleReady,
      offer: handleOffer,
      answer: handleAnswer,
      ice: handleIce,
      connected: handleSignalingConnected,
      disconnected: handleSignalingDisconnected,
    }
  }, [
    handleCallUpdated,
    handleReady,
    handleOffer,
    handleAnswer,
    handleIce,
    handleSignalingConnected,
    handleSignalingDisconnected,
  ])

  // Cleanup on unmount.

  useEffect(() => {
    return () => {
      disposeSession()
    }
  }, [disposeSession])

  const restartIce = useCallback(() => {
    const session = sessionRef.current
    if (!session?.peer || !session.initialNegotiationCompleted) {
      return
    }

    void enqueue(session, async () => {
      session.offerRecoveryExhausted = false
      session.peer?.restartIce()
    })
  }, [enqueue])

  async function toggleCamera() {
    const session = sessionRef.current
    const peer = session?.peer
    if (!session || !peer) {
      return
    }
    if (media.localStream?.getVideoTracks().some((track) => track.readyState === 'live')) {
      session.offerRecoveryExhausted = false
      media.removeCamera((track) => {
        const sender = peer.getSenders().find((candidate) => candidate.track === track)
        if (sender) {
          peer.removeTrack(sender)
        }
      })
    } else {
      await media.addCamera((track, stream) => {
        if (isCurrent(session)) {
          session.offerRecoveryExhausted = false
          session.peer?.addTrack(track, stream)
        }
      })
    }
  }

  return {
    localStream: media.localStream,
    remoteStream,
    localScreenStream,
    remoteScreenStream,
    startScreenShare,
    stopScreenShare,

    connectionState,
    signalingState: hub.connectionState,

    microphoneEnabled: media.microphoneEnabled,
    cameraEnabled: media.cameraEnabled,

    isAcquiring: media.isAcquiring,
    mediaError: media.error,

    toggleMicrophone: media.toggleMicrophone,
    toggleCamera,

    reconnectSignaling: hub.reconnect,
    restartIce,

    start,
    stop,
  }
}
