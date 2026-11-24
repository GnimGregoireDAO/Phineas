import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import ClientDetailPage from './ClientDetailPage'

const get = vi.fn()
const client = { get }

vi.mock('../../shared/api/useApiClient', () => ({
    useApiClient: () => client,
}))

function renderDetail() {
    return render(
        <MemoryRouter initialEntries={['/clients/c1']}>
            <Routes>
                <Route path="/clients/:clientId" element={<ClientDetailPage />} />
            </Routes>
        </MemoryRouter>,
    )
}

describe('ClientDetailPage', () => {
    beforeEach(() => {
        get.mockReset()
    })

    it('renders the client profile', async () => {
        get.mockResolvedValue({
            id: 'c1',
            name: 'Client Alpha',
            email: 'alpha@example.com',
            phone: null,
            address: '1 rue Exemple',
        })

        renderDetail()

        expect(await screen.findByRole('heading', { name: 'Client Alpha' })).toBeInTheDocument()
        expect(screen.getByText('alpha@example.com')).toBeInTheDocument()
        expect(screen.getByText('1 rue Exemple')).toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'Modifier' })).toHaveAttribute('href', '/clients/c1/edit')
    })

    it('shows the not-found state on 404', async () => {
        get.mockRejectedValue(new ApiError(404, 'The requested client does not exist.'))

        renderDetail()

        expect(await screen.findByText('Client introuvable')).toBeInTheDocument()
    })
})