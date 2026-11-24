const dateFormat = new Intl.DateTimeFormat('fr-CA', { dateStyle: 'medium', timeStyle: 'short' })

export function formatFileSize(sizeBytes: number): string {
  if (sizeBytes < 1024 * 1024) {
    return `${Math.max(1, Math.ceil(sizeBytes / 1024))} Ko`
  }

  return `${(sizeBytes / (1024 * 1024)).toFixed(1).replace('.', ',')} Mo`
}

export function formatUploadedAt(value: string): string {
  return dateFormat.format(new Date(value))
}