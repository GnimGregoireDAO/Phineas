import { fireEvent, render, screen } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { CallingContext } from './callingContext'
import { CallHistoryEntry } from './CallHistoryEntry'
import { callingMessages } from './messages'
import type { CallHistoryResponse } from './types'

it('shows an unread missed call with separate actions to call back and mark it read', () => {
  const startCall = vi.fn()
  const markMissedRead = vi.fn()
  const entry: CallHistoryResponse = {
    id: 'missed',
    callerId: 'caller',
    recipientId: 'recipient',
    conversationId: 'conversation',
    status: 'Missed',
    type: 'Video',
    terminationReason: 'RingingTimeout',
    createdAt: '2026-12-07T12:00:00Z',
    endedAt: '2026-12-07T12:00:30Z',
    connectedAt: null,
    durationSeconds: 0,
    isMissedCallUnread: true,
  }
  render(
    <CallingContext.Provider value={{
      call: null, busy: false, missedCount: 1, historyRevision: 0,
      startCall, markMissedRead,
    }}>
      <CallHistoryEntry entry={entry} userId="recipient" />
    </CallingContext.Provider>,
  )

  expect(screen.getByText(callingMessages.incoming)).toBeInTheDocument()
  expect(screen.getByText(callingMessages.type.Video + ' · ' + callingMessages.status.Missed))
    .toBeInTheDocument()
  fireEvent.click(screen.getByRole('button', { name: callingMessages.callAgain }))
  fireEvent.click(screen.getByRole('button', { name: callingMessages.markRead }))
  expect(startCall).toHaveBeenCalledWith(entry.conversationId, 'Video')
  expect(markMissedRead).toHaveBeenCalledWith(entry.id)
})
