import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { useAuth } from '@clerk/react'
import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr'
import { useApiClient } from '../../shared/api/useApiClient'
import { useCurrentProfile } from '../auth/currentProfile'
import {
  acceptCall,
  cancelCall,
  declineCall,
  endCall,
  initiateCall,
  markCallConnected,
} from './api'
import {
  CallingContext,
  type CallingContextValue,
  type IncomingCallView,
} from './callingContext'
import { callsHubUrl } from './hubConfig'
import type { CallResponse, CallType, SignalingEvent } from './types'
import './calling.css'

interface CallingProviderProps { children: ReactNode }

export function CallingProvider({ children }: CallingProviderProps) {
  const client = useApiClient()
  const { getToken } = useAuth()
  const { state: profileState } = useCurrentProfile()
  const currentUserId =
    profileState.status === 'ready' ? profileState.profile.id : null
  const connectionRef = useRef<HubConnection | null>(null)
  const peerRef = useRef<RTCPeerConnection | null>(null)
  const localStreamRef = useRef<MediaStream | null>(null)
  const screenStreamRef = useRef<MediaStream | null>(null)
  const [activeCall, setActiveCall] = useState<CallResponse | null>(null)
  const [incomingCall, setIncomingCall] = useState<IncomingCallView | null>(null)
  const [localStream, setLocalStream] = useState<MediaStream | null>(null)
  const [remoteStream, setRemoteStream] = useState<MediaStream | null>(null)
  const [screenStream, setScreenStream] = useState<MediaStream | null>(null)
  const [microphoneEnabled, setMicrophoneEnabled] = useState(true)
  const [cameraEnabled, setCameraEnabled] = useState(true)
  const [isMinimized, setMinimized] = useState(false)
  const [connectionStatus, setConnectionStatus] =
    useState<CallingContextValue['connectionStatus']>('connecting')
  const activeCallRef = useRef<CallResponse | null>(null)

  useEffect(() => {
    activeCallRef.current = activeCall
  }, [activeCall])

  const cleanupMedia = useCallback(() => {
    for (const stream of [localStreamRef.current, screenStreamRef.current]) {
      stream?.getTracks().forEach(track => track.stop())
    }
    peerRef.current?.close()
    peerRef.current = null
    localStreamRef.current = null
    screenStreamRef.current = null
    setLocalStream(null)
    setRemoteStream(null)
    setScreenStream(null)
  }, [])

  const getPeer = useCallback(() => {
    if (peerRef.current) return peerRef.current
    const peer = new RTCPeerConnection({
      iceServers: [
        { urls: 'stun:stun.l.google.com:19302' },
      ],
    })
    peer.onicecandidate = event => {
      const call = activeCallRef.current
      if (!event.candidate || !call || !currentUserId) return
      const recipientId =
        call.initiatorId === currentUserId
          ? call.recipientId
          : call.initiatorId
      void connectionRef.current?.invoke(
        'SendIceCandidate',
        call.id,
        recipientId,
        event.candidate,
      )
    }
    peer.ontrack = event => {
      const stream = event.streams[0] ?? new MediaStream([event.track])
      setRemoteStream(stream)
    }
    peer.onconnectionstatechange = () => {
      if (peer.connectionState === 'connected' && activeCallRef.current) {
        setConnectionStatus('connected')
        void markCallConnected(client, activeCallRef.current.id)
      }
      if (peer.connectionState === 'disconnected' || peer.connectionState === 'failed') {
        setConnectionStatus('reconnecting')
      }
    }
    peerRef.current = peer
    return peer
  }, [client, currentUserId])

  const startMedia = useCallback(async (callType: CallType) => {
    const stream = await navigator.mediaDevices.getUserMedia({
      audio: true,
      video: callType === 'Video',
    })
    localStreamRef.current = stream
    setLocalStream(stream)
    const peer = getPeer()
    stream.getTracks().forEach(track => peer.addTrack(track, stream))
    return stream
  }, [getPeer])

  useEffect(() => {
    let active = true
    const connection = new HubConnectionBuilder()
      .withUrl(callsHubUrl(), {
        accessTokenFactory: async () => {
          const token = await getToken()
          if (!token) throw new Error('Missing authentication token.')
          return token
        },
      })
      .withAutomaticReconnect()
      .build()
    connectionRef.current = connection

    connection.on('IncomingCall', (event: Omit<IncomingCallView, 'status' | 'id'> & { callId: string }) => {
      if (!active) return
      setIncomingCall({
        id: event.callId,
        conversationId: event.conversationId,
        initiatorId: event.initiatorId,
        initiatorDisplayName: event.initiatorDisplayName,
        callType: event.callType,
        ringingExpiresAt: event.ringingExpiresAt,
        status: 'Ringing',
      })
    })
    connection.on('CallAccepted', (event: { callId: string }) => {
      if (activeCallRef.current && event.callId === activeCallRef.current.id) {
        setActiveCall(call => call ? { ...call, status: 'Accepted' } : call)
        void (async () => {
          const call = activeCallRef.current
          if (!call || !currentUserId) return
          const recipientId =
            call.initiatorId === currentUserId
              ? call.recipientId
              : call.initiatorId
          const peer = getPeer()
          const offer = await peer.createOffer()
          await peer.setLocalDescription(offer)
          await connection.invoke('SendOffer', call.id, recipientId, offer)
        })()
      }
    })
    connection.on('CallEnded', () => {
      if (!active) return
      cleanupMedia()
      setActiveCall(null)
      setIncomingCall(null)
    })
    connection.on('SdpOffer', async (event: SignalingEvent) => {
      const description = event.payload as RTCSessionDescriptionInit
      const peer = getPeer()
      await peer.setRemoteDescription(description)
      const answer = await peer.createAnswer()
      await peer.setLocalDescription(answer)
      const call = activeCallRef.current
      if (call) {
        void connection.invoke('SendAnswer', call.id, event.senderId, answer)
      }
    })
    connection.on('SdpAnswer', async (event: SignalingEvent) => {
      await getPeer().setRemoteDescription(
        event.payload as RTCSessionDescriptionInit,
      )
    })
    connection.on('IceCandidate', async (event: SignalingEvent) => {
      await getPeer().addIceCandidate(
        event.payload as RTCIceCandidateInit,
      )
    })
    connection.onreconnecting(() => setConnectionStatus('reconnecting'))
    connection.onreconnected(() => setConnectionStatus('connected'))
    connection.onclose(() => setConnectionStatus('disconnected'))

    void connection.start()
      .then(() => active && setConnectionStatus('connected'))
      .catch(() => active && setConnectionStatus('disconnected'))

    return () => {
      active = false
      void connection.stop()
    }
  }, [cleanupMedia, getPeer, getToken, currentUserId])

  const initiate = useCallback(async (
    conversationId: string,
    callType: CallType,
  ) => {
    const call = await initiateCall(client, conversationId, callType)
    setActiveCall(call)
    await startMedia(callType)
  }, [client, startMedia])

  const accept = useCallback(async () => {
    if (!incomingCall) return
    const call = await acceptCall(client, incomingCall.id)
    setIncomingCall(null)
    setActiveCall(call)
    await startMedia(call.callType)
  }, [client, incomingCall, startMedia])

  const decline = useCallback(async () => {
    if (!incomingCall) return
    await declineCall(client, incomingCall.id)
    setIncomingCall(null)
  }, [client, incomingCall])

  const cancel = useCallback(async () => {
    if (!activeCall) return
    await cancelCall(client, activeCall.id)
    cleanupMedia()
    setActiveCall(null)
  }, [activeCall, cleanupMedia, client])

  const end = useCallback(async () => {
    if (!activeCall) return
    await endCall(client, activeCall.id)
    cleanupMedia()
    setActiveCall(null)
  }, [activeCall, cleanupMedia, client])

  const toggleMicrophone = useCallback(() => {
    setMicrophoneEnabled(enabled => {
      localStreamRef.current?.getAudioTracks()
        .forEach(track => { track.enabled = !enabled })
      return !enabled
    })
  }, [])

  const toggleCamera = useCallback(async () => {
    setCameraEnabled(enabled => {
      localStreamRef.current?.getVideoTracks()
        .forEach(track => { track.enabled = !enabled })
      return !enabled
    })
  }, [])

  const switchToVideo = useCallback(async () => {
    if (!activeCall) return
    await startMedia('Video')
    setCameraEnabled(true)
  }, [activeCall, startMedia])

  const switchToAudio = useCallback(async () => {
    localStreamRef.current?.getVideoTracks()
      .forEach(track => track.stop())
  }, [])

  const startScreenShare = useCallback(async () => {
    if (!navigator.mediaDevices.getDisplayMedia) {
      throw new Error('Screen sharing is not supported.')
    }
    const stream = await navigator.mediaDevices.getDisplayMedia({
      video: true,
      audio: false,
    })
    screenStreamRef.current = stream
    setScreenStream(stream)
    const peer = getPeer()
    stream.getTracks().forEach(track => peer.addTrack(track, stream))
    if (activeCall) {
      const recipientId =
        currentUserId && activeCall.initiatorId === currentUserId
          ? activeCall.recipientId
          : activeCall.initiatorId
      await connectionRef.current?.invoke(
        'SendScreenState',
        activeCall.id,
        recipientId,
        true,
      )
    }
  }, [activeCall, currentUserId, getPeer])

  const stopScreenShare = useCallback(() => {
    screenStreamRef.current?.getTracks().forEach(track => track.stop())
    screenStreamRef.current = null
    setScreenStream(null)
  }, [])

  const value = useMemo(() => ({
    activeCall,
    incomingCall,
    localStream,
    remoteStream,
    screenStream,
    microphoneEnabled,
    cameraEnabled,
    isMinimized,
    initiate,
    accept,
    decline,
    cancel,
    end,
    toggleMicrophone,
    toggleCamera,
    switchToAudio,
    switchToVideo,
    startScreenShare,
    stopScreenShare,
    setMinimized,
    connectionStatus,
  }), [
    activeCall, incomingCall, localStream, remoteStream, screenStream,
    microphoneEnabled, cameraEnabled, isMinimized, initiate, accept,
    decline, cancel, end, toggleMicrophone, toggleCamera, switchToAudio,
    switchToVideo, startScreenShare, stopScreenShare, connectionStatus,
  ])

  const elapsed = activeCall?.connectedAt
    ? Math.max(0, Math.floor((Date.now() - Date.parse(activeCall.connectedAt)) / 1000))
    : 0

  return (
    <CallingContext.Provider value={value}>
      {children}
      {incomingCall && (
        <section className="calling-incoming" role="dialog" aria-label="Incoming call">
          <p><strong>{incomingCall.initiatorDisplayName}</strong> — {incomingCall.callType} call</p>
          <div className="calling-incoming-actions">
            <button type="button" onClick={() => void decline()}>Decline</button>
            <button type="button" onClick={() => void accept()}>Accept</button>
          </div>
        </section>
      )}
      {activeCall && (
        <section className={`calling-float ${isMinimized ? 'is-minimized' : ''}`} aria-label="Active call">
          <header className="calling-header">
            <div>
              <strong>{activeCall.initiatorId === activeCall.recipientId ? activeCall.recipientDisplayName : activeCall.recipientDisplayName}</strong>
              <span> · {activeCall.status} · {elapsed}s</span>
            </div>
            <button type="button" onClick={() => setMinimized(!isMinimized)}>
              {isMinimized ? 'Expand' : 'Minimize'}
            </button>
          </header>
          {!isMinimized && (
            <div className="calling-video">
              <video autoPlay muted playsInline ref={element => {
                if (element) element.srcObject = localStream
              }} />
              <video autoPlay playsInline ref={element => {
                if (element) element.srcObject = screenStream ?? remoteStream
              }} />
            </div>
          )}
          <div className="calling-controls">
            <button type="button" onClick={toggleMicrophone}>
              {microphoneEnabled ? 'Mute' : 'Unmute'}
            </button>
            <button type="button" onClick={() => void toggleCamera()}>
              {cameraEnabled ? 'Camera off' : 'Camera on'}
            </button>
            <button type="button" onClick={() => void startScreenShare()}>
              Share
            </button>
            <button type="button" onClick={() => void end()}>
              End
            </button>
          </div>
        </section>
      )}
    </CallingContext.Provider>
  )
}
