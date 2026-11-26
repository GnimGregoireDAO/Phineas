export type DocumentFormat = 'Pdf' | 'Image'

export type DocumentParentType = 'vehicle' | 'client' | 'transaction'

export interface DocumentParent {
  type: DocumentParentType
  id: string
}

export interface DocumentItem {
  id: string
  fileName: string
  format: DocumentFormat
  contentType: string
  sizeBytes: number
  isSensitive: boolean
  uploadedAt: string
  clientId: string | null
  vehicleId: string | null
  transactionId: string | null
}

export interface DocumentPage {
  items: DocumentItem[]
  page: number
  pageSize: number
  totalCount: number
}