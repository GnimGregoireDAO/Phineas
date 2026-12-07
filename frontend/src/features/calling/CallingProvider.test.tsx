import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { CallingProvider } from './CallingProvider'
import type { CallResponse } from './types'
import type { useWebRTC } from './useWebRTC'

const mocks = vi.hoisted(() => ({
  accept: vi.fn(),
  start: vi.fn(async () => {}),
  stop: vi.fn(async () => {}),
  handlers: {} as Parameters<typeof useWebRTC>[0],
  client: {},
}))

vi.mock('../auth/currentProfile', () => ({
  useCurrentProfile: () => ({ state: { status: 'ready', profile: { id: 'recipient', isActive: true } } }),
}))
vi.mock('../../shared/api/useApiClient', () => ({ useApiClient: () => mocks.client }))
vi.mock('../messaging/api', () => ({
  getConversation: async () => ({ recipientDisplayName: 'Camille' }),
}))
vi.mock('./api', () => ({
  acceptCall: mocks.accept,
  getCurrentCall: async () => null,
  countUnreadMissedCalls: async () => ({ count: 0 }),
}))
vi.mock('./useWebRTC', () => ({
  useWebRTC: (handlers: typeof mocks.handlers) => {
    mocks.handlers = handlers
    return {
      start: mocks.start, stop: mocks.stop,
      connectionState: 'new', signalingState: 'connected',
    }
  },
}))

it('accepts an incoming call under the shared provider and keeps it open when the page changes', async () => {
  const incoming = {
    id: 'call-id', conversationId: 'conversation-id',
    callerId: 'caller', recipientId: 'recipient', type: 'Audio', status: 'Ringing',
    serverTime: '2026-12-07T10:00:00Z', mediaConnectionGeneration: 0,
  } as CallResponse
  const connecting = {
    ...incoming, status: 'Connecting', mediaConnectionGeneration: 1,
  } satisfies CallResponse
  mocks.accept.mockResolvedValue(connecting)

  const view = render(<CallingProvider><main>Dashboard</main></CallingProvider>)
  await act(async () => {})
  await act(async () => { mocks.handlers.onIncomingCall?.(incoming) })
  await screen.findByText('Camille')

  fireEvent.click(screen.getByRole('button', { name: /Accepter|Accept|Aceptar/ }))
  await waitFor(() => expect(mocks.start).toHaveBeenCalledWith(connecting))
  expect(mocks.accept).toHaveBeenCalledWith(mocks.client, incoming.id, {
    endpointId: expect.any(String),
  })

  view.rerender(<CallingProvider><main>Messages</main></CallingProvider>)
  expect(screen.getByText('Messages')).toBeInTheDocument()
  expect(screen.getByText('Camille')).toBeInTheDocument()
  expect(mocks.start).toHaveBeenCalledTimes(1)
  expect(mocks.stop).not.toHaveBeenCalled()
})
