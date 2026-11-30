import { useTranslation } from 'react-i18next'

interface LoadingStateProps {
  message?: string
}

function LoadingState({ message }: LoadingStateProps) {
  const { t } = useTranslation()

  return (
    <div className="dashboard-loading" role="status" aria-live="polite">
      {message ?? t('loading')}
    </div>
  )
}

export default LoadingState