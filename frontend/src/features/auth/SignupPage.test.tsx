import { render, screen } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import SignupPage from './SignupPage'

vi.mock('@clerk/react', () => ({
  Show: ({ when, children }: { when: string; children: ReactNode }) =>
    when === 'signed-out' ? children : null,
  SignUp: (props: Record<string, unknown>) => (
    <div data-testid="clerk-sign-up" data-has-metadata={'unsafeMetadata' in props} />
  ),
}))

describe('SignupPage', () => {
  it('offers no account type choice and sends no role metadata', () => {
    render(
      <MemoryRouter>
        <SignupPage />
      </MemoryRouter>,
    )

    expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
    expect(screen.queryByLabelText(/type de compte/i)).not.toBeInTheDocument()
    expect(screen.getByTestId('clerk-sign-up')).toHaveAttribute('data-has-metadata', 'false')
  })
})
