import { useTranslation } from 'react-i18next'

interface ErrorStateProps {
  message: string
  onRetry: () => void
  title?: string
  headingLevel?: 'h1' | 'h2'
}

function ErrorState({ message, onRetry, title, headingLevel: Heading = 'h1' }: ErrorStateProps) {
  const { t } = useTranslation()

  return (
    <section className="dashboard-error" role="alert">
      <Heading>{title ?? t('loadErrorTitle')}</Heading>
      <p>{message}</p>
      <button className="dashboard-retry" onClick={onRetry} type="button">
        {t('retry')}
      </button>
    </section>
  )
}

export default ErrorState