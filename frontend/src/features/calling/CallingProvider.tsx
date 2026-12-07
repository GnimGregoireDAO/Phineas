import { useCallback, useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { useCurrentProfile } from '../auth/currentProfile'
import { useApiClient } from '../../shared/api/useApiClient'
import {
  acceptCall, cancelCall, countUnreadMissedCalls, declineCall, endCall,
  getCall, getCallIceServers, getCurrentCall, initiateCall, markMissedCallAsRead, recordCallHeartbeat,
  reportMediaFailure, startCallReconnection,
} from './api'
import { CallingContext } from './callingContext'
import { CallWindow } from './CallWindow'
import { useWebRTC } from './useWebRTC'
import type { CallResponse, CallType } from './types'
import { useCallRinging } from './useCallRinging'
import { configuredIceServers } from './iceConfig'

const terminal = new Set(['Completed', 'Missed', 'Declined', 'Cancelled', 'Failed'])
const heartbeatInterval = 10_000
const mediaFailureGrace = 4_000

export function CallingProvider({ children }: { children: ReactNode }) {
  const { state } = useCurrentProfile()
  if (state.status !== 'ready' || !state.profile.isActive) {
    return children
  }

  return <CallingSession key={state.profile.id} userId={state.profile.id}>{children}</CallingSession>
}

function CallingSession({ children, userId }: { children: ReactNode; userId: string }) {
  const client = useApiClient()
  const [endpointId] = useState(() => crypto.randomUUID())
  const [call, setCall] = useState<CallResponse | null>(null)
  const [ownedCallId, setOwnedCallId] = useState<string | null>(null)
  const [missedCount, setMissedCount] = useState(0)
  const [historyRevision, setHistoryRevision] = useState(0)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<unknown>(null)
  const current = useRef<CallResponse | null>(null)
  const actionPending = useRef(false)
  const missedRequest = useRef(0)

  const refreshMissed = useCallback(async () => {
    const request = ++missedRequest.current
    try {
      const count = await countUnreadMissedCalls(client)
      if (request === missedRequest.current) {
        setMissedCount(count.count)
      }
    } catch {
      // Keep the last count until the connection synchronizes.
    }
  }, [client])

  const applyCall = useCallback((update: CallResponse) => {
    const previous = current.current
    if (previous?.id === update.id) {
      if (
        previous.mediaConnectionGeneration > update.mediaConnectionGeneration ||
        Date.parse(previous.serverTime) > Date.parse(update.serverTime) ||
        (terminal.has(previous.status) && !terminal.has(update.status))
      ) {
        return
      }
    } else if (previous && !terminal.has(previous.status) && terminal.has(update.status)) {
      return
    }

    current.current = update
    setCall(update)
    if (terminal.has(update.status) && previous?.status !== update.status) {
      setHistoryRevision((revision) => revision + 1)
    }
  }, [])

  const synchronize = useCallback(async () => {
    const previous = current.current
    try {
      const latest = await getCurrentCall(client)
      if (latest) {
        if (current.current === previous || latest.id === current.current?.id) {
          applyCall(latest)
        }
      } else if (current.current === previous && previous && !terminal.has(previous.status)) {
        const confirmed = await getCall(client, previous.id)
        if (current.current === previous) {
          applyCall(confirmed)
        }
      }
    } catch {
      // A network failure does not change the media state.
    }
    await refreshMissed()
  }, [applyCall, client, refreshMissed])

  const webRTC = useWebRTC({
    client,
    currentUserId: userId,
    endpointId,
    activeCallId: call?.status === 'Active' && call.id === ownedCallId ? call.id : null,
    iceServers: configuredIceServers,
    getTurnCredentials: ({ callId, endpointId, generation }, signal) =>
      getCallIceServers(client, callId, { endpointId, generation }, signal),
    onIncomingCall: applyCall,
    onCallUpdated: applyCall,
    onMediaConnected: applyCall,
    onSignalingConnected: () => { void synchronize() },
    onMissedCall: () => {
      setHistoryRevision((revision) => revision + 1)
      void refreshMissed()
    },
    onMissedCallRead: () => {
      setHistoryRevision((revision) => revision + 1)
      void refreshMissed()
    },
    onError: setError,
  })
  const { start, stop, connectionState, restartIce } = webRTC
  const owned = call !== null && call.id === ownedCallId
  const callId = call?.id
  const generation = call?.mediaConnectionGeneration
  const status = call?.status
  const mediaCall = owned && (status === 'Connecting' || status === 'Reconnecting' || status === 'Active')
  const startedGeneration = useRef<string | null>(null)
  const restartedGeneration = useRef<string | null>(null)

  useEffect(() => {
    let active = true
    queueMicrotask(() => {
      if (active) {
        void synchronize()
      }
    })
    return () => { active = false }
  }, [synchronize])

  useEffect(() => {
    if (!mediaCall && startedGeneration.current !== null) {
      startedGeneration.current = null
      void stop()
      return
    }

    const latest = current.current
    if (!mediaCall || !latest || (status !== 'Connecting' && status !== 'Reconnecting')) {
      return
    }

    const key = latest.id + ':' + generation
    if (startedGeneration.current !== key) {
      startedGeneration.current = key
      void start(latest).catch(async (reason: unknown) => {
        setError(reason)
        if (current.current?.id === latest.id && current.current.mediaConnectionGeneration === generation) {
          try {
            applyCall(await reportMediaFailure(client, latest.id, { endpointId, generation }))
          } catch {
            void synchronize()
          }
        }
      })
    }
  }, [applyCall, client, endpointId, generation, mediaCall, start, status, stop, synchronize])

  useEffect(() => {
    if (!owned || status !== 'Active' || !callId || !generation || connectionState !== 'connected') {
      return
    }

    const controller = new AbortController()
    let pending = false
    const timer = setInterval(async () => {
      if (pending) {
        return
      }
      pending = true
      try {
        const latest = await recordCallHeartbeat(client, callId, { endpointId, generation }, controller.signal)
        if (!controller.signal.aborted) {
          applyCall(latest)
        }
      } catch {
        if (!controller.signal.aborted) {
          void synchronize()
        }
      } finally {
        pending = false
      }
    }, heartbeatInterval)

    return () => {
      clearInterval(timer)
      controller.abort()
    }
  }, [applyCall, callId, client, connectionState, endpointId, generation, owned, status, synchronize])

  useEffect(() => {
    if (connectionState === 'connected') {
      restartedGeneration.current = null
    }
    if (
      !owned || status !== 'Active' || !callId || !generation ||
      (connectionState !== 'failed' && connectionState !== 'disconnected')
    ) {
      return
    }

    const controller = new AbortController()
    const key = callId + ':' + generation
    const firstAttempt = restartedGeneration.current !== key
    if (firstAttempt) {
      restartedGeneration.current = key
      restartIce()
    }
    const timer = setTimeout(async () => {
      try {
        const latest = await startCallReconnection(client, callId, { endpointId, generation }, controller.signal)
        if (!controller.signal.aborted) {
          applyCall(latest)
        }
      } catch (reason) {
        if (!controller.signal.aborted) {
          setError(reason)
          void synchronize()
        }
      }
    }, firstAttempt ? mediaFailureGrace : 0)
    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [applyCall, callId, client, connectionState, endpointId, generation, owned, restartIce, status, synchronize])

  async function perform(action: () => Promise<CallResponse>, claim = false) {
    if (actionPending.current) {
      return
    }

    actionPending.current = true
    setBusy(true)
    setError(null)
    try {
      const latest = await action()
      if (claim) {
        setOwnedCallId(latest.id)
      }
      applyCall(latest)
    } catch (reason) {
      setError(reason)
      void synchronize()
    } finally {
      actionPending.current = false
      setBusy(false)
    }
  }

  function startCall(conversationId: string, type: CallType) {
    if (current.current && !terminal.has(current.current.status)) {
      return
    }
    void perform(() => initiateCall(client, { conversationId, endpointId, type }), true)
  }

  function markMissedRead(id: string) {
    void markMissedCallAsRead(client, id).then(() => {
      setHistoryRevision((revision) => revision + 1)
      void refreshMissed()
    }).catch(setError)
  }

  const ringing = call?.status === 'Ringing'
    ? call.callerId === userId ? owned ? 'outgoing' : null : 'incoming'
    : null
  useCallRinging(ringing, call?.serverTime, call?.ringingExpiresAt)

  return (
    <CallingContext.Provider value={{
      call, busy: busy || Boolean(call && !terminal.has(call.status)), missedCount,
      historyRevision, startCall, markMissedRead,
    }}>
      {children}
      <CallWindow
        key={call?.id}
        call={call}
        userId={userId}
        owned={owned}
        pending={busy}
        error={error}
        media={webRTC}
        onAccept={() => call && void perform(() => acceptCall(client, call.id, { endpointId }), true)}
        onDecline={() => call && void perform(() => declineCall(client, call.id))}
        onCancel={() => call && void perform(() => cancelCall(client, call.id, { endpointId }))}
        onEnd={() => call && void perform(() => endCall(client, call.id, { endpointId }))}
        onDismiss={() => {
          if (call && terminal.has(call.status)) {
            current.current = null
            setCall(null)
          }
          setError(null)
        }}
        onError={setError}
      />
    </CallingContext.Provider>
  )
}
