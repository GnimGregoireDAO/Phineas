import { useId, useState, type ChangeEvent, type FormEvent } from 'react'
import { useApiClient } from '../../../shared/api/useApiClient'
import { useApiResource } from '../../../shared/api/useApiResource'
import ErrorState from '../../../shared/ui/ErrorState'
import LoadingState from '../../../shared/ui/LoadingState'
import { useCurrentProfile } from '../../auth/currentProfile'
import { deleteDocument, downloadDocument, listDocuments, uploadDocument } from '../api'
import { acceptAttribute } from '../constants'
import { describeDocumentError } from '../errors'
import { formatFileSize, formatUploadedAt } from '../format'
import { documentMessages } from '../messages'
import type { DocumentItem, DocumentParentType } from '../types'
import { preflightFile } from '../validation'
import '../documents.css'

interface DocumentPanelProps {
  parentType: DocumentParentType
  parentId: string
}

function DocumentPanel({ parentType, parentId }: DocumentPanelProps) {
  const client = useApiClient()
  const { hasRole } = useCurrentProfile()
  const canManage = hasRole('Director', 'SalesAdvisor')
  const headingId = useId()
  const fileInputId = useId()
  const sensitiveId = useId()
  const resource = useApiResource(
    (signal) => listDocuments(client, { type: parentType, id: parentId }, signal),
    [client, parentType, parentId],
  )
  const [file, setFile] = useState<File | null>(null)
  const [isSensitive, setIsSensitive] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [uploadError, setUploadError] = useState<string>()
  const [actionError, setActionError] = useState<string>()
  const [confirmingDeleteId, setConfirmingDeleteId] = useState<string>()
  const [fileInputKey, setFileInputKey] = useState(0)

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const selected = event.target.files?.[0] ?? null
    setFile(selected)
    setUploadError(selected ? preflightFile(selected) ?? undefined : undefined)
  }

  async function handleUpload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (!file) {
      return
    }

    const problem = preflightFile(file)
    if (problem) {
      setUploadError(problem)
      return
    }

    setUploading(true)
    setUploadError(undefined)

    try {
      await uploadDocument(client, file, { type: parentType, id: parentId }, isSensitive)
      setFile(null)
      setIsSensitive(false)
      setFileInputKey((current) => current + 1)
      resource.reload()
    } catch (error) {
      setUploadError(describeDocumentError(error))
    } finally {
      setUploading(false)
    }
  }

  async function handleDownload(item: DocumentItem) {
    setActionError(undefined)

    try {
      await downloadDocument(client, item)
    } catch (error) {
      setActionError(describeDocumentError(error))
    }
  }

  async function handleDelete(item: DocumentItem) {
    setActionError(undefined)

    try {
      await deleteDocument(client, item.id)
      setConfirmingDeleteId(undefined)
      resource.reload()
    } catch (error) {
      setActionError(describeDocumentError(error))
    }
  }

  const visibleItems =
    resource.status === 'ready'
      ? resource.data.items.filter((item) => canManage || !item.isSensitive)
      : []

  return (
    <section aria-labelledby={headingId} className="panel document-panel">
      <h2 id={headingId}>{documentMessages.title}</h2>

      {canManage ? (
        <form className="document-upload" noValidate onSubmit={handleUpload}>
          <div className="form-field">
            <label htmlFor={fileInputId}>{documentMessages.fileLabel}</label>
            <input
              accept={acceptAttribute}
              aria-describedby={uploadError ? `${fileInputId}-error` : undefined}
              aria-invalid={uploadError ? true : undefined}
              id={fileInputId}
              key={fileInputKey}
              onChange={handleFileChange}
              type="file"
            />
            {uploadError ? (
              <p className="field-error" id={`${fileInputId}-error`} role="alert">
                {uploadError}
              </p>
            ) : null}
          </div>
          <div className="document-upload-row">
            <label className="document-check" htmlFor={sensitiveId}>
              <input
                checked={isSensitive}
                id={sensitiveId}
                onChange={(event) => setIsSensitive(event.target.checked)}
                type="checkbox"
              />
              {documentMessages.sensitiveLabel}
            </label>
            <button disabled={uploading || !file || Boolean(uploadError)} type="submit">
              {uploading ? documentMessages.uploading : documentMessages.upload}
            </button>
          </div>
          <p className="field-hint">{documentMessages.sensitiveHint}</p>
        </form>
      ) : null}

      {actionError ? (
        <p className="form-banner" role="alert">
          {actionError}
        </p>
      ) : null}

      {resource.status === 'loading' ? <LoadingState message={documentMessages.loading} /> : null}

      {resource.status === 'error' ? (
        <ErrorState
          headingLevel="h2"
          message={describeDocumentError(resource.error)}
          onRetry={resource.reload}
          title={documentMessages.errorTitle}
        />
      ) : null}

      {resource.status === 'ready' && visibleItems.length === 0 ? (
        <p className="document-empty">{documentMessages.empty}</p>
      ) : null}

      {visibleItems.length > 0 ? (
        <ul className="document-list">
          {visibleItems.map((item) => (
            <li className="document-row" key={item.id}>
              <span>
                <span className="document-name">{item.fileName}</span>
                {item.isSensitive ? (
                  <span className="document-badge">{documentMessages.sensitiveBadge}</span>
                ) : null}
                <span className="document-meta">
                  {documentMessages.formats[item.format] ?? item.format} · {formatFileSize(item.sizeBytes)} ·{' '}
                  {formatUploadedAt(item.uploadedAt)}
                </span>
              </span>
              <span className="document-actions">
                <button
                  aria-label={documentMessages.download(item.fileName)}
                  onClick={() => handleDownload(item)}
                  type="button"
                >
                  {documentMessages.downloadShort}
                </button>
                {canManage && confirmingDeleteId !== item.id ? (
                  <button
                    aria-label={documentMessages.remove(item.fileName)}
                    onClick={() => setConfirmingDeleteId(item.id)}
                    type="button"
                  >
                    {documentMessages.removeShort}
                  </button>
                ) : null}
                {canManage && confirmingDeleteId === item.id ? (
                  <>
                    <button onClick={() => handleDelete(item)} type="button">
                      {documentMessages.confirmRemove}
                    </button>
                    <button onClick={() => setConfirmingDeleteId(undefined)} type="button">
                      {documentMessages.cancel}
                    </button>
                  </>
                ) : null}
              </span>
            </li>
          ))}
        </ul>
      ) : null}
    </section>
  )
}

export default DocumentPanel