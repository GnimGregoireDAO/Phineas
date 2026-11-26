import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { RouterProvider, createMemoryRouter, useParams } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../shared/api/ApiError'
import ClientCreatePage from './ClientCreatePage'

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
            { path: '/clients/new', element: <ClientCreatePage /> },
            { path: '/clients/:clientId', element: <LocationProbe /> },
        ],
        { initialEntries: ['/clients/new'] },
    )
}

async function fillValid(user: ReturnType<typeof userEvent.setup>) {
    await user.type(screen.getByLabelText('Nom'), 'Client Alpha')
    await user.type(screen.getByLabelText('Courriel'), 'Alpha@Example.com')
}

describe('ClientCreatePage', () => {
    beforeEach(() => {
        post.mockReset()
    })

    it('creates the client then opens its profile', async () => {
        const user = userEvent.setup()
        post.mockResolvedValue({ id: 'c9', name: 'Client Alpha', email: 'alpha@example.com', phone: null, address: null })
        const router = createRouter()

        render(<RouterProvider router={router} />)
        await fillValid(user)
        await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

        expect(await screen.findByText('Fiche c9')).toBeInTheDocument()
        expect(post).toHaveBeenCalledWith('/clients', {
            body: { name: 'Client Alpha', email: 'alpha@example.com', phone: null, address: null },
        })
    })

    it('blocks submission when the form is invalid', async () => {
        const user = userEvent.setup()
        const router = createRouter()

        render(<RouterProvider router={router} />)
        await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

        expect(await screen.findByText('Le nom est obligatoire.')).toBeInTheDocument()
        expect(screen.getByLabelText('Nom')).toHaveAttribute('aria-invalid', 'true')
        expect(post).not.toHaveBeenCalled()
    })

    it('maps a duplicate e-mail conflict onto the e-mail field and keeps the values', async () => {
        const user = userEvent.setup()
        post.mockRejectedValue(new ApiError(409, 'A client with this e-mail address already exists.'))
        const router = createRouter()

        render(<RouterProvider router={router} />)
        await fillValid(user)
        await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

        expect(await screen.findByText('Ce courriel est déjà utilisé par un autre client.')).toBeInTheDocument()
        expect(screen.getByLabelText('Courriel')).toHaveAttribute('aria-invalid', 'true')
        expect(screen.getByLabelText('Nom')).toHaveValue('Client Alpha')
        expect(router.state.location.pathname).toBe('/clients/new')
    })

    it('shows a banner when the failure is not field-specific', async () => {
        const user = userEvent.setup()
        post.mockRejectedValue(new ApiError(500, 'Le service est indisponible.'))
        const router = createRouter()

        render(<RouterProvider router={router} />)
        await fillValid(user)
        await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

        expect(await screen.findByRole('alert')).toHaveTextContent('Le service est indisponible.')
        expect(router.state.location.pathname).toBe('/clients/new')
    })
})