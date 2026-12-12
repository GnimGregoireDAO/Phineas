import { screen } from '@testing-library/react'
import { Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createFakeApiClient, pending, renderWithProviders } from '../../test/utils'
import { documentMessages } from '../documents/messages'
import { listingMessages } from '../listings/messages'
import { messages } from './messages'
import type { Vehicle } from './types'
import VehicleDetailPage from './VehicleDetailPage'

const client = createFakeApiClient()

vi.mock('../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

const vehicle: Vehicle = {
  id: 'v1',
  make: 'Honda',
  model: 'Civic',
  year: 2022,
  mileage: 18500,
  vin: null,
  color: null,
  description: null,
  status: 'Available',
  qrCode: 'STK-1',
}

const emptyDocuments = { items: [], page: 1, pageSize: 50, totalCount: 0 }
const emptyAnnouncements = { items: [], page: 1, pageSize: 20, totalCount: 0 }

function respond() {
  client.get.mockImplementation(async (path: string) => {
    switch (path.split('?', 1)[0]) {
      case '/vehicles/v1':
        return vehicle
      case '/documents':
        return emptyDocuments
      case '/announcements':
        return emptyAnnouncements
      default:
        throw new Error(`Unexpected API request: ${path}`)
    }
  })
}

function renderDetail(roles: ('Director' | 'SalesAdvisor' | 'MechanicPreparer')[]) {
  return renderWithProviders(
    <Routes>
      <Route element={<VehicleDetailPage />} path="/vehicles/:vehicleId" />
    </Routes>,
    { route: '/vehicles/v1', roles },
  )
}

describe('VehicleDetailPage states and roles', () => {
  beforeEach(() => {
    client.get.mockReset()
  })

  it('shows the loading state while the vehicle is requested', () => {
    client.get.mockReturnValue(pending())

    renderDetail(['Director'])

    expect(screen.getByText(messages.detailLoading)).toBeInTheDocument()
  })

  it('gives a Mechanic/Preparer the documents but no edit, delete or listing actions', async () => {
    respond()

    renderDetail(['MechanicPreparer'])

    expect(await screen.findByRole('heading', { name: 'Honda Civic' })).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: documentMessages.title })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: messages.editAction })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: messages.deleteButton })).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: listingMessages.title })).not.toBeInTheDocument()
  })

  it('gives a Sales Advisor the edit and listing actions but not the deletion', async () => {
    respond()

    renderDetail(['SalesAdvisor'])

    expect(await screen.findByRole('link', { name: messages.editAction })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: listingMessages.title })).toBeInTheDocument()
    expect(await screen.findByText(listingMessages.announcementsEmpty)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: messages.deleteButton })).not.toBeInTheDocument()
  })
})
