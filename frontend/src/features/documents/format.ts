import { currentLanguage, currentLocale } from '../../i18n'

const units = {
  fr: { kilo: 'Ko', mega: 'Mo', separator: ',' },
  en: { kilo: 'KB', mega: 'MB', separator: '.' },
  es: { kilo: 'KB', mega: 'MB', separator: ',' },
}

export function formatFileSize(sizeBytes: number): string {
  const unit = units[currentLanguage()]

  if (sizeBytes < 1024 * 1024) {
    return `${Math.max(1, Math.ceil(sizeBytes / 1024))} ${unit.kilo}`
  }

  return `${(sizeBytes / (1024 * 1024)).toFixed(1).replace('.', unit.separator)} ${unit.mega}`
}

export function formatUploadedAt(value: string): string {
  return new Intl.DateTimeFormat(currentLocale(), { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value))
}