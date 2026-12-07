
export interface PeerConnectionOptions {
  iceServers?: RTCIceServer[]

  onIceCandidate?: (
    candidate: RTCIceCandidate,
  ) => void

  onTrack?: (
    event: RTCTrackEvent,
  ) => void

  onConnectionStateChange?: (
    state: RTCPeerConnectionState,
  ) => void

  onIceConnectionStateChange?: (
    state: RTCIceConnectionState,
  ) => void

  onSignalingStateChange?: (
    state: RTCSignalingState,
  ) => void

  onNegotiationNeeded?: () => void
}

// Default configuration for local development.

export const DEFAULT_ICE_SERVERS: RTCIceServer[] = [
  {
    urls: 'stun:stun.l.google.com:19302',
  },
]

export function isWebRTCSupported(): boolean {
  return typeof RTCPeerConnection !== 'undefined'
}

// Create a peer connection.

export function createPeerConnection(
  options: PeerConnectionOptions = {},
): RTCPeerConnection {
  if (!isWebRTCSupported()) {
    throw new Error('WebRTC is not supported.')
  }

  const configuration: RTCConfiguration = {
    iceServers:
      options.iceServers ?? DEFAULT_ICE_SERVERS,

    iceTransportPolicy: 'all',

    bundlePolicy: 'max-bundle',
  }

  const connection =
    new RTCPeerConnection(configuration)

  connection.onicecandidate = (event) => {
    if (event.candidate?.candidate) {
      options.onIceCandidate?.(event.candidate)
    }
  }

  connection.ontrack = (event) => {
    options.onTrack?.(event)
  }

  connection.onconnectionstatechange = () => {
    options.onConnectionStateChange?.(
      connection.connectionState,
    )
  }

  connection.oniceconnectionstatechange = () => {
    options.onIceConnectionStateChange?.(
      connection.iceConnectionState,
    )
  }

  connection.onsignalingstatechange = () => {
    options.onSignalingStateChange?.(
      connection.signalingState,
    )
  }

  connection.onnegotiationneeded = () => {
    options.onNegotiationNeeded?.()
  }

  return connection
}

// Attach local media tracks.

export function attachLocalStream(
  connection: RTCPeerConnection,
  stream: MediaStream,
): RTCRtpSender[] {
  const senders: RTCRtpSender[] = []

  for (const track of stream.getTracks()) {
    if (track.readyState !== 'live') {
      continue
    }

    const existingSender = connection
      .getSenders()
      .find((sender) => sender.track === track)

    if (existingSender) {
      senders.push(existingSender)
      continue
    }

    const sender = connection.addTrack(
      track,
      stream,
    )

    senders.push(sender)
  }

  return senders
}

// Collect remote tracks into a single stream.

export function attachRemoteTrack(
  stream: MediaStream,
  track: MediaStreamTrack,
): void {
  const alreadyAttached = stream
    .getTracks()
    .some((existing) => existing.id === track.id)

  if (!alreadyAttached) {
    stream.addTrack(track)
  }
}

// Create and apply an SDP offer.

export async function createOffer(
  connection: RTCPeerConnection,
  iceRestart = false,
): Promise<string> {
  const offer = await connection.createOffer({
    iceRestart,
  })

  await connection.setLocalDescription(offer)

  const sdp = connection.localDescription?.sdp

  if (!sdp) {
    throw new Error('Missing local SDP offer.')
  }

  return sdp
}

// Create and apply an SDP answer.

export async function createAnswer(
  connection: RTCPeerConnection,
): Promise<string> {
  const answer = await connection.createAnswer()

  await connection.setLocalDescription(answer)

  const sdp = connection.localDescription?.sdp

  if (!sdp) {
    throw new Error('Missing local SDP answer.')
  }

  return sdp
}

// Apply the remote SDP description.

export async function applyRemoteDescription(
  connection: RTCPeerConnection,
  type: 'offer' | 'answer',
  sdp: string,
): Promise<void> {
  await connection.setRemoteDescription({
    type,
    sdp,
  })
}

// Release the peer connection.

export function closePeerConnection(
  connection: RTCPeerConnection | null,
): void {
  if (!connection) {
    return
  }

  connection.onicecandidate = null
  connection.ontrack = null
  connection.onconnectionstatechange = null
  connection.oniceconnectionstatechange = null
  connection.onsignalingstatechange = null
  connection.onnegotiationneeded = null

  if (connection.signalingState !== 'closed') {
    connection.close()
  }
}
