import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { RouterProvider, createMemoryRouter, useParams } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import ClientEditPage from './ClientEditPage'

const get = vi.fn()
const post = vi.fn()
const put = vi.fn()
const del = vi.fn()
const client = { get, post, put, del }

vi.mock('../../shared/api/useApiClient', () => ({
    useApiClient: () => client,
}))

function LocationProbe() {
    const { clientId } = useParams()
    return <p>Fiche {clientId}</p>
}

function createRouter() {
    return createMemoryRouter(
        [
            { path: '/clients/:clientId/edit', element: <ClientEditPage /> },
            { path: '/clients/:clientId', element: <LocationProbe /> },
        ],
        { initialEntries: ['/clients/c1/edit'] },
    )
}

describe('ClientEditPage', () => {
    beforeEach(() => {
        get.mockReset()
        put.mockReset()
    })

    it('loads the client, saves the changes and opens the profile', async () => {
        const user = userEvent.setup()
        get.mockResolvedValue({
            id: 'c1',
            name: 'Client Alpha',
            email: 'alpha@example.com',
            phone: '514 555-0000',
            address: null,
        })
        put.mockResolvedValue({ id: 'c1' })
        const router = createRouter()

        render(<RouterProvider router={router} />)

        const name = await screen.findByLabelText('Nom')
        expect(screen.getByLabelText('Téléphone')).toHaveValue('514 555-0000')

        await user.clear(name)
        await user.type(name, 'Client Alpha Modifié')
        await user.clear(screen.getByLabelText('Téléphone'))
        await user.click(screen.getByRole('button', { name: 'Enregistrer les modifications' }))

        expect(await screen.findByText('Fiche c1')).toBeInTheDocument()
        expect(put).toHaveBeenCalledWith('/clients/c1', {
            body: { name: 'Client Alpha Modifié', email: 'alpha@example.com', phone: null, address: null },
        })
    })

    it('shows the not-found state when the client does not exist', async () => {
        get.mockRejectedValue(new ApiError(404, 'The requested client does not exist.'))
        const router = createRouter()

        render(<RouterProvider router={router} />)

        expect(await screen.findByText('Client introuvable')).toBeInTheDocument()
        expect(put).not.toHaveBeenCalled()
    })
})