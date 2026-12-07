import { useEffect, useRef, useState } from 'react'
import { useApiClient } from '../../../shared/api/useApiClient'
import { useApiResource } from '../../../shared/api/useApiResource'
import { listMessagingUsers } from '../api'
import { messagingMessages } from '../messages'

interface NewConversationDialogProps {
  isCreating: boolean
  error: Error | null
  onCreate: (recipientId: string) => void
  onCancel: () => void
  onClearError: () => void
}

const PAGE_SIZE = 20
const DEBOUNCE_MS = 300

export function NewConversationDialog({
  isCreating,
  error,
  onCreate,
  onCancel,
  onClearError,
}: NewConversationDialogProps) {
  const client = useApiClient()

  const dialogRef = useRef<HTMLDialogElement>(null)

  const [draftSearch, setDraftSearch] = useState('')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)

  const [selectedRecipientId, setSelectedRecipientId] =
    useState<string | null>(null)

  useEffect(() => {
    const dialog = dialogRef.current

    if (dialog && !dialog.open) {
      dialog.showModal?.()
    }

    return () => {
      if (dialog?.open) {
        dialog.close()
      }
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setSearch(draftSearch.trim())
      setPage(1)
    }, DEBOUNCE_MS)

    return () => window.clearTimeout(timer)
  }, [draftSearch])

  const resource = useApiResource(
    (signal) =>
      listMessagingUsers(
        client,
        {
          search,
          page,
          pageSize: PAGE_SIZE,
        },
        signal,
      ),
    [client, search, page],
  )

  const totalPages =
    resource.status === 'ready'
      ? Math.max(
          1,
          Math.ceil(resource.data.totalCount / PAGE_SIZE),
        )
      : 1

  const selectedUser =
    resource.status === 'ready'
      ? resource.data.items.find(
          (user) => user.id === selectedRecipientId,
        )
      : undefined

  function handlePageChange(nextPage: number) {
    setSelectedRecipientId(null)
    setPage(nextPage)
    onClearError()
  }

  return (
    <dialog
      ref={dialogRef}
      className="messaging-dialog"
      aria-labelledby="messaging-dialog-title"
      onCancel={(event) => {
        event.preventDefault()

        if (!isCreating) {
          onCancel()
        }
      }}
    >
      <h2 id="messaging-dialog-title">
        {messagingMessages.newConversation}
      </h2>

      <div className="form-field">
        <label htmlFor="messaging-user-search">
          {messagingMessages.searchUsers}
        </label>

        <input
          id="messaging-user-search"
          type="search"
          value={draftSearch}
          disabled={isCreating}
          placeholder={messagingMessages.searchPlaceholder}
          onChange={(event) => {
            setDraftSearch(event.target.value)
            setSelectedRecipientId(null)
            onClearError()
          }}
        />
      </div>

      {resource.status === 'loading' && (
        <p className="messaging-state" role="status">
          {messagingMessages.loadingUsers}
        </p>
      )}

      {resource.status === 'error' && (
        <div className="messaging-state" role="alert">
          <p>{messagingMessages.loadUsersFailed}</p>

          <button
            type="button"
            onClick={resource.reload}
          >
            {messagingMessages.retry}
          </button>
        </div>
      )}

      {resource.status === 'ready' && (
        <>
          {resource.data.items.length === 0 ? (
            <p className="messaging-state">
              {messagingMessages.noUsers}
            </p>
          ) : (
            <fieldset
              className="messaging-user-list"
              disabled={isCreating}
            >
              <legend>
                {messagingMessages.selectRecipient}
              </legend>

              {resource.data.items.map((user) => (
                <label
                  key={user.id}
                  className="messaging-user-option"
                >
                  <input
                    type="radio"
                    name="messaging-recipient"
                    value={user.id}
                    checked={selectedRecipientId === user.id}
                    onChange={() => {
                      setSelectedRecipientId(user.id)
                      onClearError()
                    }}
                  />

                  <span>{user.displayName}</span>
                </label>
              ))}
            </fieldset>
          )}

          {totalPages > 1 && (
            <nav className="messaging-pagination">
              <button
                type="button"
                disabled={page <= 1 || isCreating}
                aria-label={messagingMessages.previousPage}
                onClick={() => handlePageChange(page - 1)}
              >
                ‹
              </button>

              <span>
                {messagingMessages.pageIndicator(
                  page,
                  totalPages,
                )}
              </span>

              <button
                type="button"
                disabled={page >= totalPages || isCreating}
                aria-label={messagingMessages.nextPage}
                onClick={() => handlePageChange(page + 1)}
              >
                ›
              </button>
            </nav>
          )}
        </>
      )}

      {error && (
        <p className="form-banner" role="alert">
          {messagingMessages.createConversationFailed}
        </p>
      )}

      <div className="form-actions">
        <button
          type="button"
          disabled={
            !selectedUser
            || isCreating
            || draftSearch.trim() !== search
          }
          onClick={() => {
            if (selectedUser) {
              onCreate(selectedUser.id)
            }
          }}
        >
          {isCreating
            ? messagingMessages.creatingConversation
            : messagingMessages.startConversation}
        </button>

        <button
          type="button"
          disabled={isCreating}
          onClick={onCancel}
        >
          {messagingMessages.cancel}
        </button>
      </div>
    </dialog>
  )
}