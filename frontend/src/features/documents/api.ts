import type { ApiClient } from '../../shared/api/useApiClient'
import { documentPageSize } from './constants'
import type { DocumentItem, DocumentPage, DocumentParent } from './types'

export function listDocuments(
  client: ApiClient,
  parent: DocumentParent,
  signal?: AbortSignal,
): Promise<DocumentPage> {
  const query = new URLSearchParams({
    [`${parent.type}Id`]: parent.id,
    page: '1',
    pageSize: String(documentPageSize),
  })

  return client.get<DocumentPage>(`/documents?${query.toString()}`, { signal })
}

export function uploadDocument(
  client: ApiClient,
  file: File,
  parent: DocumentParent,
  isSensitive: boolean,
): Promise<DocumentItem> {
  const form = new FormData()
  form.append('file', file, file.name)
  form.append(`${parent.type}Id`, parent.id)
  form.append('isSensitive', isSensitive ? 'true' : 'false')

  return client.postForm<DocumentItem>('/documents', form)
}

export function deleteDocument(client: ApiClient, documentId: string): Promise<void> {
  return client.del<void>(`/documents/${encodeURIComponent(documentId)}`)
}

export async function downloadDocument(client: ApiClient, item: DocumentItem): Promise<void> {
  const blob = await client.getBlob(`/documents/${encodeURIComponent(item.id)}/content`)
  const url = URL.createObjectURL(blob)

  try {
    const link = document.createElement('a')
    link.href = url
    link.download = item.fileName
    link.rel = 'noopener'
    document.body.appendChild(link)
    link.click()
    link.remove()
  } finally {
    URL.revokeObjectURL(url)
  }
}