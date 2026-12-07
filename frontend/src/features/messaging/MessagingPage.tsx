import { useEffect, useRef, useState } from 'react'

import { useCalling } from '../calling/callingContext'
import { useCallHistory } from '../calling/useCallHistory'
import { callingMessages } from '../calling/messages'
import { useCurrentProfile } from '../auth/currentProfile'
import { useApiClient } from '../../shared/api/useApiClient'
import { useApiResource } from '../../shared/api/useApiResource'

import { getConversation } from './api'
import { useMessaging } from './messagingContext'
import { messagingMessages } from './messages'
import { useConversations } from './useConversations'
import { useMessages } from './useMessages'

import { ConversationList } from './components/ConversationList'
import { MessageList } from './components/MessageList'
import { MessageComposer } from './components/MessageComposer'
import { NewConversationDialog } from './components/NewConversationDialog'

import './messaging.css'

function ConversationPanel({
  conversationId,
  currentUserId,
  onBack,
}: {
  conversationId: string
  currentUserId: string
  onBack: () => void
}) {
  const client = useApiClient()
  const calling = useCalling()
  const callHistory = useCallHistory(conversationId)

  const {
    messageRevision,
    refresh,
  } = useMessaging()

  const conversation = useApiResource(
    (signal) =>
      getConversation(client, conversationId, signal),
    [client, conversationId],
  )

  const {
    messages,
    isLoading,
    loadError,
    hasOlderMessages,
    isSending,
    sendError,
    readError,
    send,
    markAsRead,
    reload,
    loadOlderMessages,
    clearSendError,
  } = useMessages(conversationId)

  const previousRevision = useRef(messageRevision)

  const confirmedReadSequence = useRef(0)
  const readInProgress = useRef(false)
  const isMounted = useRef(false)

  useEffect(() => {
    isMounted.current = true

    return () => {
      isMounted.current = false
    }
  }, [])

  const [readAttempt, setReadAttempt] = useState(0)

  useEffect(() => {
    if (previousRevision.current !== messageRevision) {
      previousRevision.current = messageRevision
      void reload()
    }
  }, [messageRevision, reload])

  const lastReadSequence =
    conversation.status === 'ready'
      ? conversation.data.lastReadSequence
      : 0

  const lastMessageSequence =
    messages[messages.length - 1]?.sequenceNumber ?? 0

  useEffect(() => {
    confirmedReadSequence.current = Math.max(
      confirmedReadSequence.current,
      lastReadSequence,
    )
  }, [lastReadSequence])

  useEffect(() => {
    if (
      conversation.status !== 'ready'
      || isLoading
      || loadError
      || lastMessageSequence <= confirmedReadSequence.current
    ) {
      return
    }

    let active = true

    async function synchronizeReadState() {
      if (
        !active
        || document.visibilityState !== 'visible'
        || readInProgress.current
        || lastMessageSequence <= confirmedReadSequence.current
      ) {
        return
      }

      readInProgress.current = true

      try {
        const success = await markAsRead(
          lastMessageSequence,
        )

        if (success) {
          confirmedReadSequence.current = Math.max(
            confirmedReadSequence.current,
            lastMessageSequence,
          )

          refresh()

          if (active && isMounted.current) {
            setReadAttempt((current) => current + 1)
          }
        }
      } finally {
        readInProgress.current = false

        if (!active && isMounted.current) {
          setReadAttempt((current) => current + 1)
        }
      }
    }

    void synchronizeReadState()

    const handleVisibilityChange = () => {
      void synchronizeReadState()
    }

    document.addEventListener(
      'visibilitychange',
      handleVisibilityChange,
    )

    return () => {
      active = false

      document.removeEventListener(
        'visibilitychange',
        handleVisibilityChange,
      )
    }
  }, [
    conversation.status,
    isLoading,
    loadError,
    lastMessageSequence,
    markAsRead,
    refresh,
    readAttempt,
  ])

  async function handleSend(
    content: string,
  ): Promise<boolean> {
    const success = await send(content)

    if (success) {
      refresh()
    } else {
      void reload()
    }

    return success
  }

  return (
    <section className="messaging-conversation-panel">
      <header className="messaging-conversation-header">
        <button
          type="button"
          className="messaging-back-button"
          onClick={onBack}
        >
          ← {messagingMessages.back}
        </button>

        {conversation.status === 'ready' && (
          <div>
            <h2>
              {conversation.data.recipientDisplayName}
            </h2>

            <p>
              {messagingMessages.privateConversation}
            </p>
          </div>
        )}
        {conversation.status === 'ready' && calling && (
          <div className="calling-controls">
            <button type="button" disabled={calling.busy} onClick={() => calling.startCall(conversationId, 'Audio')}>
              {callingMessages.type.Audio}
            </button>
            <button type="button" disabled={calling.busy} onClick={() => calling.startCall(conversationId, 'Video')}>
              {callingMessages.type.Video}
            </button>
          </div>
        )}
      </header>

      {conversation.status === 'loading' && (
        <p className="messaging-state" role="status">
          {messagingMessages.loadingMessages}
        </p>
      )}

      {conversation.status === 'error' && (
        <div className="messaging-state" role="alert">
          <p>
            {messagingMessages.loadMessagesFailed}
          </p>

          <button
            type="button"
            onClick={conversation.reload}
          >
            {messagingMessages.retry}
          </button>
        </div>
      )}

      {conversation.status === 'ready' && (
        <>
          {callHistory.error && <p role="alert">{callingMessages.historyError}</p>}
          <MessageList
            messages={messages}
            calls={callHistory.calls}
            onLoadOlderCalls={callHistory.hasOlder ? callHistory.loadOlder : undefined}
            currentUserId={currentUserId}
            recipientDisplayName={
              conversation.data.recipientDisplayName
            }
            isLoading={isLoading}
            error={loadError}
            hasOlderMessages={hasOlderMessages}
            onLoadOlder={() => {
              void loadOlderMessages()
            }}
            onRetry={() => {
              void reload()
            }}
          />

          {readError && (
            <div
              className="messaging-read-error"
              role="alert"
            >
              <p>
                {messagingMessages.markAsReadFailed}
              </p>

              <button
                type="button"
                onClick={() => {
                  setReadAttempt(
                    (current) => current + 1,
                  )
                }}
              >
                {messagingMessages.retry}
              </button>
            </div>
          )}

          <MessageComposer
            isSending={isSending}
            disabled={
              loadError !== null
              || (isLoading && messages.length === 0)
            }
            error={sendError}
            onSend={handleSend}
            onClearError={clearSendError}
          />
        </>
      )}
    </section>
  )
}

function MessagingWorkspace({
  currentUserId,
}: {
  currentUserId: string
}) {
  const {
    connectionState,
    revision,
    reconnect,
    refresh,
  } = useMessaging()

  const {
    resource,
    page,
    totalPages,
    setPage,
    selectedConversationId,
    selectConversation,
    startConversation,
    isCreating,
    creationError,
    clearCreationError,
    reload,
  } = useConversations()

  const [dialogOpen, setDialogOpen] = useState(false)

  const previousRevision = useRef(revision)

  useEffect(() => {
    if (previousRevision.current !== revision) {
      previousRevision.current = revision
      reload()
    }
  }, [revision, reload])

  async function handleCreateConversation(
    recipientId: string,
  ) {
    const conversation = await startConversation(
      recipientId,
    )

    if (conversation) {
      setDialogOpen(false)
      refresh()
    }
  }

  function openDialog() {
    clearCreationError()
    setDialogOpen(true)
  }

  function closeDialog() {
    clearCreationError()
    setDialogOpen(false)
  }

  return (
    <section className="messaging-page">
      <header className="messaging-page-header">
        <h1>{messagingMessages.title}</h1>

        <div
          className={
            `messaging-connection is-${connectionState}`
          }
          role="status"
        >
          <span
            className="messaging-connection-dot"
            aria-hidden="true"
          />

          <span>
            {messagingMessages[connectionState]}
          </span>

          {connectionState === 'disconnected' && (
            <button
              type="button"
              onClick={reconnect}
            >
              {messagingMessages.reconnect}
            </button>
          )}
        </div>
      </header>

      {connectionState === 'disconnected' && (
        <p
          className="messaging-offline-banner"
          role="status"
        >
          {messagingMessages.offline}
        </p>
      )}

      <div
        className={[
          'messaging-layout',
          selectedConversationId
            ? 'has-selection'
            : '',
        ].filter(Boolean).join(' ')}
      >
        <ConversationList
          resource={resource}
          currentUserId={currentUserId}
          selectedConversationId={
            selectedConversationId
          }
          page={page}
          totalPages={totalPages}
          onSelect={selectConversation}
          onNewConversation={openDialog}
          onPageChange={setPage}
          onRetry={reload}
        />

        {selectedConversationId ? (
          <ConversationPanel
            key={selectedConversationId}
            conversationId={selectedConversationId}
            currentUserId={currentUserId}
            onBack={() => selectConversation(null)}
          />
        ) : (
          <section className="messaging-empty-panel">
            <p>
              {messagingMessages.selectConversation}
            </p>
          </section>
        )}
      </div>

      {dialogOpen && (
        <NewConversationDialog
          isCreating={isCreating}
          error={creationError}
          onCreate={(recipientId) => {
            void handleCreateConversation(recipientId)
          }}
          onCancel={closeDialog}
          onClearError={clearCreationError}
        />
      )}
    </section>
  )
}

export default function MessagingPage() {
  const { state } = useCurrentProfile()

  if (state.status !== 'ready') {
    return (
      <p role="status">
        {messagingMessages.connecting}
      </p>
    )
  }

  return (
    <MessagingWorkspace
      key={state.profile.id}
      currentUserId={state.profile.id}
    />
  )
}