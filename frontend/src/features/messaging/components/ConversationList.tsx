import type { ApiResourceState } from '../../../shared/api/useApiResource'
import { messagingMessages } from '../messages'
import type { PagedConversations } from '../types'
import { ConversationItem } from './ConversationItem'

interface ConversationListProps {
  resource: ApiResourceState<PagedConversations>
  currentUserId: string
  selectedConversationId: string | null
  page: number
  totalPages: number
  onSelect: (conversationId: string) => void
  onNewConversation: () => void
  onPageChange: (page: number) => void
  onRetry: () => void
}

export function ConversationList({
  resource,
  currentUserId,
  selectedConversationId,
  page,
  totalPages,
  onSelect,
  onNewConversation,
  onPageChange,
  onRetry,
}: ConversationListProps) {
  return (
    <aside
      className="messaging-sidebar"
      aria-label={messagingMessages.conversations}
    >
      <header className="messaging-sidebar-header">
        <h2>{messagingMessages.conversations}</h2>

        <button
          type="button"
          className="messaging-new-conversation"
          onClick={onNewConversation}
        >
          {messagingMessages.newConversation}
        </button>
      </header>

      {resource.status === 'loading' && (
        <p className="messaging-state" role="status">
          {messagingMessages.loadingConversations}
        </p>
      )}

      {resource.status === 'error' && (
        <div className="messaging-state" role="alert">
          <p>{messagingMessages.loadConversationsFailed}</p>

          <button type="button" onClick={onRetry}>
            {messagingMessages.retry}
          </button>
        </div>
      )}

      {resource.status === 'ready' && (
        <>
          {resource.data.items.length === 0 ? (
            <p className="messaging-state">
              {messagingMessages.noConversations}
            </p>
          ) : (
            <ul className="messaging-conversation-list">
              {resource.data.items.map((conversation) => (
                <li key={conversation.id}>
                  <ConversationItem
                    conversation={conversation}
                    currentUserId={currentUserId}
                    isSelected={
                      selectedConversationId === conversation.id
                    }
                    onSelect={onSelect}
                  />
                </li>
              ))}
            </ul>
          )}

          {totalPages > 1 && (
            <nav className="messaging-pagination">
              <button
                type="button"
                disabled={page <= 1}
                aria-label={messagingMessages.previousPage}
                onClick={() => onPageChange(page - 1)}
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
                disabled={page >= totalPages}
                aria-label={messagingMessages.nextPage}
                onClick={() => onPageChange(page + 1)}
              >
                ›
              </button>
            </nav>
          )}
        </>
      )}
    </aside>
  )
}