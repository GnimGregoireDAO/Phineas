interface EmptyStateProps {
  title: string
  message?: string
}

function EmptyState({ title, message }: EmptyStateProps) {
  return (
    <section className="empty-state" role="status">
      <h2>{title}</h2>
      {message ? <p>{message}</p> : null}
    </section>
  )
}

export default EmptyState
