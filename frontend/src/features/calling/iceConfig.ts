import { DEFAULT_ICE_SERVERS } from './services/peerConnection'

const stunUrls = import.meta.env.VITE_CALLING_STUN_URLS as string | undefined

export const configuredIceServers: RTCIceServer[] = stunUrls?.trim()
  ? [{ urls: stunUrls.split(',').map((url) => url.trim()).filter((url) => url.startsWith('stun:')) }]
  : DEFAULT_ICE_SERVERS
