import { messages } from '../messages'

interface ConnectionBannerProps {
  state: 'reconnecting' | 'disconnected'
  onRetry: () => void
}

// The dashboard keeps showing its last known data; this banner only says that
// live updates are interrupted.
export default function ConnectionBanner({ state, onRetry }: ConnectionBannerProps) {
  return (
    <div className="dashboard-connection" role="status">
      <p>
        {state === 'reconnecting'
          ? messages.connectionReconnecting
          : messages.connectionInterrupted}
      </p>
      <button onClick={onRetry} type="button">
        {messages.connectionRetry}
      </button>
    </div>
  )
}
