import { useRef, useState, type FormEvent } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { messagingMessages } from '../messages'
import { MAX_MESSAGE_LENGTH } from '../types'

interface MessageComposerProps {
  isSending: boolean
  disabled?: boolean
  error: Error | null
  onSend: (content: string) => Promise<boolean>
  onClearError: () => void
}

function getErrorMessage(error: Error): string {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 403:
        return messagingMessages.accessDenied

      case 404:
        return messagingMessages.conversationNotFound

      case 429:
        return messagingMessages.tooManyRequests

      case 400:
        return error.detail
    }
  }

  return messagingMessages.sendFailed
}

export function MessageComposer({
  isSending,
  disabled = false,
  error,
  onSend,
  onClearError,
}: MessageComposerProps) {
  const [content, setContent] = useState('')

  const submittingRef = useRef(false)

  const canSend =
    !disabled
    && !isSending
    && content.trim().length > 0
    && content.length <= MAX_MESSAGE_LENGTH

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!canSend || submittingRef.current) {
      return
    }

    submittingRef.current = true

    try {
      const sent = await onSend(content)

      if (sent) {
        setContent('')
      }
    } finally {
      submittingRef.current = false
    }
  }

  return (
    <form
      className="messaging-composer"
      onSubmit={handleSubmit}
    >
      {error && (
        <div className="messaging-send-error" role="alert">
          <p>{getErrorMessage(error)}</p>

          {!(error instanceof ApiError)
            || error.status >= 500 ? (
              <p>{messagingMessages.retrySendWarning}</p>
            ) : null}
        </div>
      )}

      <label
        className="visually-hidden"
        htmlFor="messaging-content"
      >
        {messagingMessages.messagePlaceholder}
      </label>

      <textarea
        id="messaging-content"
        className="messaging-composer-input"
        value={content}
        rows={3}
        maxLength={MAX_MESSAGE_LENGTH}
        disabled={disabled || isSending}
        placeholder={messagingMessages.messagePlaceholder}
        onChange={(event) => {
          setContent(event.target.value)

          if (error) {
            onClearError()
          }
        }}
      />

      <div className="messaging-composer-actions">
        <span className="messaging-counter">
          {messagingMessages.counter(
            content.length,
            MAX_MESSAGE_LENGTH,
          )}
        </span>

        <button
          type="submit"
          className="messaging-send-button"
          disabled={!canSend}
        >
          {isSending
            ? messagingMessages.sending
            : error
              ? messagingMessages.retry
              : messagingMessages.send}
        </button>
      </div>
    </form>
  )
}