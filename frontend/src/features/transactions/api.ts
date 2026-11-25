import type { ApiClient } from '../../shared/api/useApiClient'
import { searchClients } from '../clients/api'
import type {
  PagedResult,
  PaymentSession,
  SaleOptions,
  SaleVehicle,
  Transaction,
  TransactionInput,
  TransactionStatus,
} from './types'

export const TRANSACTION_PAGE_SIZE = 20
const OPTIONS_PAGE_SIZE = 100

export interface TransactionSearchParams {
  status?: TransactionStatus
  page?: number
  pageSize?: number
}

const transactionPath = (transactionId: string) => `/transactions/${encodeURIComponent(transactionId)}`

export function searchTransactions(
  client: ApiClient,
  params: TransactionSearchParams,
  signal?: AbortSignal,
): Promise<PagedResult<Transaction>> {
  const query = new URLSearchParams()

  if (params.status) {
    query.set('status', params.status)
  }

  query.set('page', String(params.page ?? 1))
  query.set('pageSize', String(params.pageSize ?? TRANSACTION_PAGE_SIZE))

  return client.get<PagedResult<Transaction>>(`/transactions?${query.toString()}`, { signal })
}

export function getTransaction(client: ApiClient, transactionId: string, signal?: AbortSignal): Promise<Transaction> {
  return client.get<Transaction>(transactionPath(transactionId), { signal })
}

export function createTransaction(client: ApiClient, input: TransactionInput): Promise<Transaction> {
  return client.post<Transaction>('/transactions', { body: input })
}

export function startPayment(client: ApiClient, transactionId: string): Promise<PaymentSession> {
  return client.post<PaymentSession>(`${transactionPath(transactionId)}/payment-session`)
}

export function approveTransaction(client: ApiClient, transactionId: string): Promise<Transaction> {
  return client.post<Transaction>(`${transactionPath(transactionId)}/approve`)
}

export function rejectTransaction(client: ApiClient, transactionId: string, reason: string): Promise<Transaction> {
  return client.post<Transaction>(`${transactionPath(transactionId)}/reject`, { body: { reason } })
}

async function sellableVehicles(client: ApiClient, status: string, signal?: AbortSignal): Promise<SaleVehicle[]> {
  const result = await client.get<PagedResult<SaleVehicle>>(
    `/vehicles?page=1&pageSize=${OPTIONS_PAGE_SIZE}&status=${status}`,
    { signal },
  )

  return result.items
}

export async function loadSaleOptions(client: ApiClient, signal?: AbortSignal): Promise<SaleOptions> {
  const [clients, available, reserved] = await Promise.all([
    searchClients(client, { pageSize: OPTIONS_PAGE_SIZE }, signal),
    sellableVehicles(client, 'Available', signal),
    sellableVehicles(client, 'Reserved', signal),
  ])

  return { clients: clients.items, vehicles: [...available, ...reserved] }
}