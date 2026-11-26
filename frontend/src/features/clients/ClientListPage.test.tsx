import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import ClientListPage from './ClientListPage'
import type { ClientSummary, PagedResult } from './types'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
    useApiClient: () => client,
}))

function renderList(initialEntry = '/clients') {
    return render(
        <MemoryRouter initialEntries={[initialEntry]}>
            <ClientListPage />
        </MemoryRouter>,
    )
}

function summary(overrides: Partial<ClientSummary> = {}): ClientSummary {
    return { id: 'c1', name: 'Client Alpha', email: 'alpha@example.com', ...overrides }
}

function page(items: ClientSummary[]): PagedResult<ClientSummary> {
    return { items, page: 1, pageSize: 20, totalCount: items.length }
}

describe('ClientListPage', () => {
    beforeEach(() => {
        get.mockReset()
    })

    it('renders the client summaries returned by the API', async () => {
        get.mockResolvedValue(page([summary(), summary({ id: 'c2', name: 'Client Beta', email: 'beta@example.com' })]))

        renderList()

        expect(await screen.findByText('Client Alpha')).toBeInTheDocument()
        expect(screen.getByText('beta@example.com')).toBeInTheDocument()
        expect(screen.getAllByRole('link', { name: 'Ouvrir' })).toHaveLength(2)
        expect(get).toHaveBeenCalledWith('/clients?page=1&pageSize=20', expect.anything())
    })

    it('shows the empty state when nothing matches', async () => {
        get.mockResolvedValue(page([]))

        renderList()

        expect(await screen.findByText('Aucun client ne correspond')).toBeInTheDocument()
    })

    it('shows the error state and retries on demand', async () => {
        get.mockRejectedValue(new ApiError(500, 'Le service est indisponible.'))
        renderList()

        const retry = await screen.findByRole('button', { name: 'Réessayer' })
        get.mockResolvedValue(page([summary()]))
        await userEvent.click(retry)

        expect(await screen.findByText('Client Alpha')).toBeInTheDocument()
        expect(get).toHaveBeenCalledTimes(2)
    })

    it('shows the forbidden page on 403', async () => {
        get.mockRejectedValue(new ApiError(403, 'Forbidden.'))

        renderList()

        expect(await screen.findByText('Accès refusé')).toBeInTheDocument()
    })

    it('sends the typed search after the debounce window', async () => {
        get.mockResolvedValue(page([summary()]))
        renderList()

        expect(await screen.findByText('Client Alpha')).toBeInTheDocument()

        vi.useFakeTimers()
        try {
            get.mockClear()

            fireEvent.change(screen.getByLabelText('Recherche'), { target: { value: 'alpha' } })

            expect(get).not.toHaveBeenCalled()

            await vi.advanceTimersByTimeAsync(350)
        } finally {
            vi.useRealTimers()
        }

        await waitFor(() =>
            expect(get).toHaveBeenCalledWith(expect.stringContaining('search=alpha'), expect.anything()),
        )
    })
})