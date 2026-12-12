import {
  render,
  screen,
} from '@testing-library/react'

import { describe, expect, it } from 'vitest'

import { UnreadBadge } from './UnreadBadge'
import { messagingMessages } from '../messages'

describe('UnreadBadge', () => {
  it('does not render a badge when the count is zero', () => {
    const { container } = render(
      <UnreadBadge count={0} />,
    )

    expect(container).toBeEmptyDOMElement()
  })

  it('displays the unread message count', () => {
    render(
      <UnreadBadge count={5} />,
    )

    expect(
      screen.getByLabelText(
        messagingMessages.unreadMessages(5),
      ),
    ).toHaveTextContent('5')
  })

  it('caps the displayed count at 99 while preserving the accessible count', () => {
    render(
      <UnreadBadge count={150} />,
    )

    const badge = screen.getByLabelText(
      messagingMessages.unreadMessages(150),
    )

    expect(badge).toHaveTextContent('99+')

    expect(badge).toHaveAttribute(
      'title',
      messagingMessages.unreadMessages(150),
    )
  })
})
