export type { PagedResult } from '../vehicles/types'

export interface ClientSummary {
    id: string
    name: string
    email: string
}

export interface Client extends ClientSummary {
    phone: string | null
    address: string | null
}

export interface ClientInput {
    name: string
    email: string
    phone: string | null
    address: string | null
}

export interface ClientSearchParams {
    search?: string
    page?: number
    pageSize?: number
}