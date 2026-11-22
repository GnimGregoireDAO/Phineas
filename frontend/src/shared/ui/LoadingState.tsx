interface LoadingStateProps {
  message?: string
}

function LoadingState({ message = 'Chargement…' }: LoadingStateProps) {
  return (
    <main className="dashboard-loading" role="status" aria-live="polite">
      {message}
    </main>
  )
}

export default LoadingState
