import type { ClientSummary } from '../clients/types'

export type { PagedResult } from '../vehicles/types'

export type TransactionKind = 'Direct' | 'Financing'
export type TransactionStatus = 'Pending' | 'Approved' | 'Rejected'

export const TRANSACTION_STATUSES: TransactionStatus[] = ['Pending', 'Approved', 'Rejected']

export interface FinancingDetails {
  downPayment: number
  termMonths: number
  interestRate: number
  lender: string
}

export interface DirectPayment {
  method: string
  isPaid: boolean
  paidAt: string | null
}

export interface Transaction {
  id: string
  kind: TransactionKind
  status: TransactionStatus
  clientId: string
  clientName: string
  vehicleId: string
  vehicleLabel: string
  totalAmount: number
  createdByUserId: string
  createdAt: string
  decidedByUserId: string | null
  decisionAt: string | null
  rejectionReason: string | null
  payment: DirectPayment | null
  financing: FinancingDetails | null
}

export interface TransactionInput {
  clientId: string
  vehicleId: string
  kind: TransactionKind
  amount: number
  financing: FinancingDetails | null
}

export interface PaymentSession {
  clientSecret: string
  publishableKey: string
  amountInCents: number
  currency: string
}

export interface SaleVehicle {
  id: string
  make: string
  model: string
  year: number
  status: string
}

export interface SaleOptions {
  clients: ClientSummary[]
  vehicles: SaleVehicle[]
}