const money = new Intl.NumberFormat('fr-CA', { style: 'currency', currency: 'CAD' })
const dateTime = new Intl.DateTimeFormat('fr-CA', { dateStyle: 'medium', timeStyle: 'short' })

export const formatMoney = (value: number) => money.format(value)

export const formatDateTime = (value: string) => dateTime.format(new Date(value))

export const formatRate = (value: number) => `${value.toLocaleString('fr-CA')} %`