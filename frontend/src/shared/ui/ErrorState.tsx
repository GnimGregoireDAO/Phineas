interface ErrorStateProps {
  message: string
  onRetry: () => void
  title?: string
  headingLevel?: 'h1' | 'h2'
}

function ErrorState({
  message,
  onRetry,
  title = 'Impossible de charger votre espace',
  headingLevel: Heading = 'h1',
}: ErrorStateProps) {
  return (
    <section className="dashboard-error" role="alert">
      <Heading>{title}</Heading>
      <p>{message}</p>
      <button className="dashboard-retry" onClick={onRetry} type="button">
        Réessayer
      </button>
    </section>
  )
}

export default ErrorState
