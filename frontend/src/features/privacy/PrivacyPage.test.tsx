import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import PrivacyPage from './PrivacyPage'

describe('PrivacyPage', () => {
  it('publishes the privacy policy with a visible review notice and contact status', () => {
    render(<MemoryRouter><PrivacyPage /></MemoryRouter>)

    expect(screen.getByRole('heading', { name: 'Politique de confidentialité' }))
      .toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Information importante' }))
      .toBeInTheDocument()
    expect(screen.getByText(/À désigner par l’organisation/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'cai.gouv.qc.ca' }))
      .toHaveAttribute('href', 'https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees')
  })
})
