import { currentLocale } from '../../i18n'

export const formatMoney = (value: number) =>
  new Intl.NumberFormat(currentLocale(), { style: 'currency', currency: 'CAD' }).format(value)

export const formatDateTime = (value: string) =>
  new Intl.DateTimeFormat(currentLocale(), { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value))

export const formatRate = (value: number) => `${value.toLocaleString(currentLocale())} %`