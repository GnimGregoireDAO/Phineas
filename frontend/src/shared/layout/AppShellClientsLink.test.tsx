import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { CurrentProfileContext, type ProfileState } from '../../features/auth/currentProfile'
import { MessagingContext } from '../../features/messaging/messagingContext'
import AppShell from './AppShell'

const get = vi.fn().mockResolvedValue([])
const client = { get }

vi.mock('@clerk/react', () => ({
    UserButton: () => null,
}))

vi.mock('../api/useApiClient', () => ({
    useApiClient: () => client,
}))

function renderShell(roles: string[]) {
    const state: ProfileState = {
        status: 'ready',
        profile: { id: 'u1', email: 'staff@example.com', displayName: 'Staff Test', isActive: true, roles },
    }

    return render(
        <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
            <MemoryRouter initialEntries={['/dashboard']}>
                <MessagingContext.Provider
                    value={{
                        connectionState: 'connected',
                        unreadCount: 0,
                        revision: 0,
                        messageRevision: 0,
                        reconnect: vi.fn(),
                        refresh: vi.fn(),
                    }}
                >
                    <AppShell />
                </MessagingContext.Provider>
            </MemoryRouter>
        </CurrentProfileContext.Provider>,
    )
}

describe('AppShell clients link', () => {
    it('is hidden from a Mechanic/Preparer', () => {
        renderShell(['MechanicPreparer'])

        expect(screen.queryByRole('link', { name: /Clients/ })).not.toBeInTheDocument()
    })

    it('is shown to a Sales Advisor', () => {
        renderShell(['SalesAdvisor'])

        expect(screen.getByRole('link', { name: /Clients/ })).toHaveAttribute('href', '/clients')
    })
})