interface ErrorStateProps {
  message: string
  onRetry: () => void
}

function ErrorState({ message, onRetry }: ErrorStateProps) {
  return (
    <section className="dashboard-error" role="alert">
      <h1>Impossible de charger votre espace</h1>
      <p>{message}</p>
      <button className="dashboard-retry" onClick={onRetry} type="button">
        Réessayer
      </button>
    </section>
  )
}

export default ErrorState
