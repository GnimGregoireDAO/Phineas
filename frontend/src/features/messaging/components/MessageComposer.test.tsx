import {
  render,
  screen,
  fireEvent,
  waitFor,
} from '@testing-library/react'

import { describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import { messagingMessages } from '../messages'
import { MessageComposer } from './MessageComposer'

function setup(
  overrides: Partial<
    React.ComponentProps<typeof MessageComposer>
  > = {},
) {
  const props = {
    isSending: false,
    error: null,
    onSend: vi.fn(async () => true),
    onClearError: vi.fn(),
    ...overrides,
  }

  const rendered = render(
    <MessageComposer {...props} />,
  )

  const input = screen.getByRole('textbox')

  return {
    ...rendered,
    props,
    input,
  }
}

describe('MessageComposer', () => {
  it('disables sending an empty message', () => {
    setup()

    expect(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    ).toBeDisabled()
  })

  it('disables sending whitespace only', () => {
    const { input } = setup()

    fireEvent.change(input, {
      target: { value: '   ' },
    })

    expect(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    ).toBeDisabled()
  })

  it('sends a message and clears the input on success', async () => {
    const { input, props } = setup()

    fireEvent.change(input, {
      target: { value: 'Bonjour' },
    })

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    )

    expect(props.onSend)
      .toHaveBeenCalledWith('Bonjour')

    await waitFor(() => {
      expect(input).toHaveValue('')
    })
  })

  it('preserves the message when sending fails', async () => {
    const onSend = vi.fn(async () => false)

    const { input } = setup({ onSend })

    fireEvent.change(input, {
      target: { value: 'Message à conserver' },
    })

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    )

    await waitFor(() => {
      expect(onSend).toHaveBeenCalledTimes(1)
    })

    expect(input)
      .toHaveValue('Message à conserver')
  })

  it('disables the composer while sending', () => {
    const { input } = setup({
      isSending: true,
    })

    expect(input).toBeDisabled()

    expect(
      screen.getByRole('button', {
        name: messagingMessages.sending,
      }),
    ).toBeDisabled()
  })

  it('enforces the maximum message length', () => {
    const { input } = setup()

    expect(input)
      .toHaveAttribute('maxlength', '4000')

    fireEvent.change(input, {
      target: { value: 'a'.repeat(4001) },
    })

    expect(
      screen.getByRole('button', {
        name: messagingMessages.send,
      }),
    ).toBeDisabled()
  })

  it('displays the rate limit error', () => {
    setup({
      error: new ApiError(
        429,
        'Too many requests',
      ),
    })

    expect(
      screen.getByRole('alert'),
    ).toHaveTextContent(
      messagingMessages.tooManyRequests,
    )
  })

  it('warns about uncertain delivery and clears errors when editing', () => {
    const { input, props } = setup({
      error: new Error('Network unavailable'),
    })

    expect(
      screen.getByRole('alert'),
    ).toHaveTextContent(
      messagingMessages.retrySendWarning,
    )

    fireEvent.change(input, {
      target: { value: 'Bonjour' },
    })

    expect(props.onClearError)
      .toHaveBeenCalledTimes(1)
  })
})
