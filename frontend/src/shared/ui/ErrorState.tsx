interface ErrorStateProps {
  message: string
  onRetry: () => void
  title?: string
}

function ErrorState({
  message,
  onRetry,
  title = 'Impossible de charger votre espace',
}: ErrorStateProps) {
  return (
    <section className="dashboard-error" role="alert">
      <h1>{title}</h1>
      <p>{message}</p>
      <button className="dashboard-retry" onClick={onRetry} type="button">
        Réessayer
      </button>
    </section>
  )
}

export default ErrorState
