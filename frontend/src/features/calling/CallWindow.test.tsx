import { fireEvent, render, screen } from '@testing-library/react'
import type { ComponentProps } from 'react'
import { expect, it, vi } from 'vitest'
import { CallWindow } from './CallWindow'
import { callingMessages as messages } from './messages'

vi.mock('../../shared/api/useApiClient', () => {
  const client = {}
  return { useApiClient: () => client }
})
vi.mock('../messaging/api', () => ({
  getConversation: async () => ({ recipientDisplayName: 'Camille' }),
}))

type Props = ComponentProps<typeof CallWindow>

it('expands the call, switches between video and screen sharing, and keeps remote audio attached', () => {
  const remoteStream = {} as MediaStream
  const sharedStream = {} as MediaStream
  const end = vi.fn()
  const noop = () => {}
  const props = {
    call: {
      status: 'Active',
      type: 'Video',
      recipientId: 'recipient',
    } as NonNullable<Props['call']>,
    userId: 'recipient',
    owned: true,
    pending: false,
    error: null,
    onAccept: noop,
    onDecline: noop,
    onCancel: noop,
    onEnd: end,
    onDismiss: noop,
    onError: noop,
    media: {
      remoteStream,
      signalingState: 'connected',
    } as Props['media'],
  }
  const renderCall = (remoteScreenStream: MediaStream | null) => (
    <CallWindow {...props} media={{ ...props.media, remoteScreenStream }} />
  )

  const { container, rerender } = render(renderCall(null))
  const window = screen.getByRole('complementary', { name: messages.title })
  const audio = container.querySelector('audio')
  expect(audio?.srcObject).toBe(remoteStream)
  expect(screen.getByRole('button', { name: messages.screenView })).toBeDisabled()

  fireEvent.click(screen.getByRole('button', { name: messages.expand }))
  expect(window).toHaveClass('calling-window--expanded')

  rerender(renderCall(sharedStream))
  expect(screen.getByRole('button', { name: messages.screenView })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByLabelText(messages.remoteScreen)).toBeVisible()

  fireEvent.click(screen.getByRole('button', { name: messages.videoView }))
  expect(screen.getByLabelText(messages.remoteVideo)).toBeVisible()
  expect(screen.queryByLabelText(messages.remoteScreen)).not.toBeInTheDocument()
  expect(container.querySelector('audio')).toBe(audio)
  expect(audio?.srcObject).toBe(remoteStream)

  fireEvent.click(screen.getByRole('button', { name: messages.screenView }))
  rerender(renderCall(null))
  expect(screen.getByLabelText(messages.remoteVideo)).toBeVisible()
  expect(screen.getByRole('button', { name: messages.videoView })).toHaveAttribute('aria-pressed', 'true')

  fireEvent.click(screen.getByRole('button', { name: messages.minimize }))
  expect(window).not.toHaveClass('calling-window--expanded')
  expect(screen.getByLabelText(messages.remoteVideo)).not.toBeVisible()
  fireEvent.click(screen.getByRole('button', { name: messages.restore }))
  expect(window).toHaveClass('calling-window--expanded')
  fireEvent.click(screen.getByRole('button', { name: messages.normalSize }))
  expect(window).not.toHaveClass('calling-window--expanded')
  fireEvent.click(screen.getByRole('button', { name: messages.end }))
  expect(end).toHaveBeenCalledOnce()
})
