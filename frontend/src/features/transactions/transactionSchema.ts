import type { TransactionInput, TransactionKind } from './types'

export const transactionLimits = {
  maxAmount: 10_000_000,
  maxTermMonths: 120,
  maxLenderLength: 200,
  maxRejectionReasonLength: 2000,
} as const

export interface TransactionFormValues {
  clientId: string
  vehicleId: string
  kind: TransactionKind
  amount: string
  downPayment: string
  termMonths: string
  interestRate: string
  lender: string
}

export function emptyTransactionFormValues(prefill: { clientId?: string; vehicleId?: string } = {}): TransactionFormValues {
  return {
    clientId: prefill.clientId ?? '',
    vehicleId: prefill.vehicleId ?? '',
    kind: 'Direct',
    amount: '',
    downPayment: '',
    termMonths: '',
    interestRate: '',
    lender: '',
  }
}

const messages = {
  clientRequired: 'Choisissez un client.',
  vehicleRequired: 'Choisissez un véhicule.',
  amountInvalid: 'Entrez un montant valide.',
  amountPositive: 'Le montant doit être supérieur à 0.',
  amountTooHigh: 'Le montant ne peut pas dépasser 10 000 000 $.',
  amountCents: 'Le montant ne peut pas avoir plus de deux décimales.',
  downPaymentInvalid: 'Entrez une mise de fonds valide (0 ou plus).',
  downPaymentTooHigh: 'La mise de fonds doit être inférieure au montant total.',
  termInvalid: `La durée doit être un nombre entier entre 1 et ${transactionLimits.maxTermMonths} mois.`,
  rateInvalid: 'Le taux doit être entre 0 et 100 %.',
  lenderRequired: 'Le prêteur est obligatoire.',
  lenderTooLong: `Le prêteur ne peut pas dépasser ${transactionLimits.maxLenderLength} caractères.`,
}

const normalize = (value: string) => value.trim().replace(/\s/g, '').replace(',', '.')

export function parseDecimal(value: string): number {
  const text = normalize(value)

  return /^-?\d+(\.\d+)?$/.test(text) ? Number(text) : Number.NaN
}

function decimalPlaces(value: string): number {
  const text = normalize(value)
  const dot = text.indexOf('.')

  return dot < 0 ? 0 : text.length - dot - 1
}

export function validateTransactionInput(values: TransactionFormValues): Record<string, string> {
  const errors: Record<string, string> = {}
  const amount = parseDecimal(values.amount)

  if (!values.clientId) {
    errors.clientId = messages.clientRequired
  }

  if (!values.vehicleId) {
    errors.vehicleId = messages.vehicleRequired
  }

  if (Number.isNaN(amount)) {
    errors.amount = messages.amountInvalid
  } else if (amount <= 0) {
    errors.amount = messages.amountPositive
  } else if (amount > transactionLimits.maxAmount) {
    errors.amount = messages.amountTooHigh
  } else if (decimalPlaces(values.amount) > 2) {
    errors.amount = messages.amountCents
  }

  if (values.kind !== 'Financing') {
    return errors
  }

  const downPayment = parseDecimal(values.downPayment)
  const termMonths = parseDecimal(values.termMonths)
  const interestRate = parseDecimal(values.interestRate)
  const lender = values.lender.trim()

  if (Number.isNaN(downPayment) || downPayment < 0) {
    errors.downPayment = messages.downPaymentInvalid
  } else if (!errors.amount && downPayment >= amount) {
    errors.downPayment = messages.downPaymentTooHigh
  }

  if (!Number.isInteger(termMonths) || termMonths < 1 || termMonths > transactionLimits.maxTermMonths) {
    errors.termMonths = messages.termInvalid
  }

  if (Number.isNaN(interestRate) || interestRate < 0 || interestRate > 100) {
    errors.interestRate = messages.rateInvalid
  }

  if (!lender) {
    errors.lender = messages.lenderRequired
  } else if (lender.length > transactionLimits.maxLenderLength) {
    errors.lender = messages.lenderTooLong
  }

  return errors
}

export function toTransactionInput(values: TransactionFormValues): TransactionInput {
  return {
    clientId: values.clientId,
    vehicleId: values.vehicleId,
    kind: values.kind,
    amount: parseDecimal(values.amount),
    financing:
      values.kind === 'Financing'
        ? {
            downPayment: parseDecimal(values.downPayment),
            termMonths: parseDecimal(values.termMonths),
            interestRate: parseDecimal(values.interestRate),
            lender: values.lender.trim(),
          }
        : null,
  }
}