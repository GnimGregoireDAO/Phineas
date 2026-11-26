import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../shared/api/ApiError'
import { CurrentProfileContext, type ProfileState } from '../../auth/currentProfile'
import { maxFileSizeBytes } from '../constants'
import { documentMessages } from '../messages'
import type { DocumentItem, DocumentPage } from '../types'
import DocumentPanel from './DocumentPanel'

const get = vi.fn()
const postForm = vi.fn()
const getBlob = vi.fn()
const del = vi.fn()
const client = { get, postForm, getBlob, del }

vi.mock('../../../shared/api/useApiClient', () => ({
  useApiClient: () => client,
}))

function item(overrides: Partial<DocumentItem> = {}): DocumentItem {
  return {
    id: 'd1',
    fileName: 'contrat.pdf',
    format: 'Pdf',
    contentType: 'application/pdf',
    sizeBytes: 2048,
    isSensitive: true,
    uploadedAt: '2026-11-20T15:30:00Z',
    clientId: null,
    vehicleId: 'v1',
    transactionId: null,
    ...overrides,
  }
}

const photo = item({
  id: 'd2',
  fileName: 'photo.png',
  format: 'Image',
  contentType: 'image/png',
  isSensitive: false,
})

function page(items: DocumentItem[]): DocumentPage {
  return { items, page: 1, pageSize: 50, totalCount: items.length }
}

function renderPanel(roles: string[] = ['Director']) {
  const state: ProfileState = {
    status: 'ready',
    profile: { id: 'u1', email: 'staff@example.com', displayName: 'Staff Test', isActive: true, roles },
  }

  return render(
    <CurrentProfileContext.Provider value={{ state, reload: vi.fn() }}>
      <DocumentPanel parentId="v1" parentType="vehicle" />
    </CurrentProfileContext.Provider>,
  )
}

function pdfFile(size?: number) {
  const file = new File(['%PDF-1.7'], 'contrat.pdf', { type: 'application/pdf' })
  if (size !== undefined) {
    Object.defineProperty(file, 'size', { value: size })
  }
  return file
}

function chooseFile(file: File) {
  fireEvent.change(screen.getByLabelText(documentMessages.fileLabel), { target: { files: [file] } })
}

describe('DocumentPanel', () => {
  beforeEach(() => {
    get.mockReset()
    postForm.mockReset()
    getBlob.mockReset()
    del.mockReset()
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('lists the documents of the parent record with the sensitive badge', async () => {
    get.mockResolvedValue(page([item(), photo]))

    renderPanel()

    expect(await screen.findByText('contrat.pdf')).toBeInTheDocument()
    expect(screen.getByText('photo.png')).toBeInTheDocument()
    expect(screen.getByText(documentMessages.sensitiveBadge)).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/documents?vehicleId=v1&page=1&pageSize=50', expect.anything())
  })

  it('rejects an oversized file before calling the API', async () => {
    get.mockResolvedValue(page([]))
    renderPanel()
    await screen.findByText(documentMessages.empty)

    chooseFile(pdfFile(maxFileSizeBytes + 1))

    expect(await screen.findByText(documentMessages.tooLarge)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: documentMessages.upload })).toBeDisabled()
    expect(postForm).not.toHaveBeenCalled()
  })

  it('rejects an unsupported file type before calling the API', async () => {
    get.mockResolvedValue(page([]))
    renderPanel()
    await screen.findByText(documentMessages.empty)

    chooseFile(new File(['notes'], 'notes.txt', { type: 'text/plain' }))

    expect(await screen.findByText(documentMessages.unsupported)).toBeInTheDocument()
    expect(postForm).not.toHaveBeenCalled()
  })

  it('uploads the file with its parent and sensitivity, then refreshes the list', async () => {
    const user = userEvent.setup()
    get.mockResolvedValueOnce(page([])).mockResolvedValueOnce(page([item()]))
    postForm.mockResolvedValue(item())
    renderPanel()
    await screen.findByText(documentMessages.empty)

    chooseFile(pdfFile())
    await user.click(screen.getByLabelText(documentMessages.sensitiveLabel))
    await user.click(screen.getByRole('button', { name: documentMessages.upload }))

    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(await screen.findByText('contrat.pdf')).toBeInTheDocument()
    const [path, form] = postForm.mock.calls[0] as [string, FormData]
    expect(path).toBe('/documents')
    expect(form.get('vehicleId')).toBe('v1')
    expect(form.get('isSensitive')).toBe('true')
    expect((form.get('file') as File).name).toBe('contrat.pdf')
  })

  it.each([
    [400, documentMessages.unsupported],
    [403, documentMessages.denied],
    [413, documentMessages.tooLarge],
    [503, documentMessages.storageUnavailable],
  ])('shows a clear message when the upload fails with %i', async (status, expected) => {
    const user = userEvent.setup()
    get.mockResolvedValue(page([]))
    postForm.mockRejectedValue(new ApiError(status, 'Problem.'))
    renderPanel()
    await screen.findByText(documentMessages.empty)

    chooseFile(pdfFile())
    await user.click(screen.getByRole('button', { name: documentMessages.upload }))

    expect(await screen.findByText(expected)).toBeInTheDocument()
  })

  it('downloads through an object URL that is revoked once', async () => {
    const user = userEvent.setup()
    const createObjectURL = vi.fn(() => 'blob:document')
    const revokeObjectURL = vi.fn()
    URL.createObjectURL = createObjectURL
    URL.revokeObjectURL = revokeObjectURL
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    get.mockResolvedValue(page([item()]))
    getBlob.mockResolvedValue(new Blob(['%PDF-1.7'], { type: 'application/pdf' }))
    renderPanel()

    await user.click(await screen.findByRole('button', { name: documentMessages.download('contrat.pdf') }))

    await waitFor(() => expect(revokeObjectURL).toHaveBeenCalledWith('blob:document'))
    expect(getBlob).toHaveBeenCalledWith('/documents/d1/content')
    expect(createObjectURL).toHaveBeenCalledTimes(1)
    expect(revokeObjectURL).toHaveBeenCalledTimes(1)
    expect(click).toHaveBeenCalledTimes(1)
  })

  it('deletes a document after confirmation and refreshes the list', async () => {
    const user = userEvent.setup()
    get.mockResolvedValueOnce(page([item()])).mockResolvedValueOnce(page([]))
    del.mockResolvedValue(undefined)
    renderPanel()

    await user.click(await screen.findByRole('button', { name: documentMessages.remove('contrat.pdf') }))
    await user.click(screen.getByRole('button', { name: documentMessages.confirmRemove }))

    await waitFor(() => expect(del).toHaveBeenCalledWith('/documents/d1'))
    expect(await screen.findByText(documentMessages.empty)).toBeInTheDocument()
  })

  it('hides upload, deletion and sensitive documents from a Mechanic/Preparer', async () => {
    get.mockResolvedValue(page([item(), photo]))

    renderPanel(['MechanicPreparer'])

    expect(await screen.findByText('photo.png')).toBeInTheDocument()
    expect(screen.queryByText('contrat.pdf')).not.toBeInTheDocument()
    expect(screen.queryByLabelText(documentMessages.fileLabel)).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: documentMessages.remove('photo.png') })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: documentMessages.download('photo.png') })).toBeInTheDocument()
  })
})