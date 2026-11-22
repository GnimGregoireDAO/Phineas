interface LoadingStateProps {
  message?: string
}

function LoadingState({ message = 'Chargement…' }: LoadingStateProps) {
  return (
    <div className="dashboard-loading" role="status" aria-live="polite">
      {message}
    </div>
  )
}

export default LoadingState
