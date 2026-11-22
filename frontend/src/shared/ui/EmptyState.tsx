import type { ReactNode } from 'react'

interface EmptyStateProps {
  title: string
  message?: string
  children?: ReactNode
}

function EmptyState({ title, message, children }: EmptyStateProps) {
  return (
    <section className="empty-state" role="status">
      <h3>{title}</h3>
      {message ? <p>{message}</p> : null}
      {children}
    </section>
  )
}

export default EmptyState
