import {
  render,
  screen,
  fireEvent,
  waitFor,
} from '@testing-library/react'

import {
  beforeEach,
  afterEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import { NewConversationDialog } from './NewConversationDialog'
import { messagingMessages } from '../messages'

const harness = vi.hoisted(() => ({
  client: {},
  listMessagingUsers: vi.fn(),
}))

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => harness.client,
}))

vi.mock('../api', () => ({
  listMessagingUsers: harness.listMessagingUsers,
}))

function setup(
  overrides: Partial<
    React.ComponentProps<typeof NewConversationDialog>
  > = {},
) {
  const props = {
    isCreating: false,
    error: null,
    onCreate: vi.fn(),
    onCancel: vi.fn(),
    onClearError: vi.fn(),
    ...overrides,
  }

  return {
    ...render(
      <NewConversationDialog {...props} />,
    ),
    props,
  }
}

describe('NewConversationDialog', () => {
  beforeEach(() => {
    vi.resetAllMocks()

    Object.defineProperty(
      HTMLDialogElement.prototype,
      'showModal',
      {
        configurable: true,
        value: function (
          this: HTMLDialogElement,
        ) {
          this.setAttribute('open', '')
        },
      },
    )

    Object.defineProperty(
      HTMLDialogElement.prototype,
      'close',
      {
        configurable: true,
        value: function (
          this: HTMLDialogElement,
        ) {
          this.removeAttribute('open')
        },
      },
    )

    harness.listMessagingUsers.mockResolvedValue({
      items: [
        {
          id: 'user-1',
          displayName: 'Alice',
        },
        {
          id: 'user-2',
          displayName: 'Bob',
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 2,
    })
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('loads eligible users and requires a selection', async () => {
    setup()

    expect(
      await screen.findByRole('radio', {
        name: 'Alice',
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByRole('radio', {
        name: 'Bob',
      }),
    ).toBeInTheDocument()

    expect(
      screen.getByRole('button', {
        name: messagingMessages.startConversation,
      }),
    ).toBeDisabled()
  })

  it('creates a conversation with the selected user', async () => {
    const { props } = setup()

    fireEvent.click(
      await screen.findByRole('radio', {
        name: 'Alice',
      }),
    )

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.startConversation,
      }),
    )

    expect(props.onCreate)
      .toHaveBeenCalledWith('user-1')
  })

  it('searches for users after the debounce delay', async () => {
    setup()

    await screen.findByRole('radio', {
      name: 'Alice',
    })

    harness.listMessagingUsers.mockResolvedValue({
      items: [
        {
          id: 'user-2',
          displayName: 'Bob',
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
    })

    fireEvent.change(
      screen.getByRole('searchbox'),
      {
        target: { value: 'Bob' },
      },
    )

    await waitFor(() => {
      expect(harness.listMessagingUsers)
        .toHaveBeenCalledWith(
          harness.client,
          {
            search: 'Bob',
            page: 1,
            pageSize: 20,
          },
          expect.any(AbortSignal),
        )

      expect(
        screen.queryByRole('radio', {
          name: 'Alice',
        }),
      ).not.toBeInTheDocument()

      expect(
        screen.getByRole('radio', {
          name: 'Bob',
        }),
      ).toBeInTheDocument()
    })
  })

  it('supports cancelling the dialog', () => {
    const { props } = setup()

    fireEvent.click(
      screen.getByRole('button', {
        name: messagingMessages.cancel,
      }),
    )

    expect(props.onCancel)
      .toHaveBeenCalledTimes(1)
  })

  it('disables interactions during conversation creation', async () => {
    setup({
      isCreating: true,
    })

    expect(
      await screen.findByRole('radio', {
        name: 'Alice',
      }),
    ).toBeDisabled()

    expect(
      screen.getByRole('searchbox'),
    ).toBeDisabled()

    expect(
      screen.getByRole('button', {
        name: messagingMessages.creatingConversation,
      }),
    ).toBeDisabled()

    expect(
      screen.getByRole('button', {
        name: messagingMessages.cancel,
      }),
    ).toBeDisabled()
  })
})
