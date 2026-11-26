import type { ApiClient } from '../../shared/api/useApiClient'
import type { Client, ClientInput, ClientSearchParams, ClientSummary, PagedResult } from './types'

export function searchClients(
    client: ApiClient,
    params: ClientSearchParams,
    signal?: AbortSignal,
): Promise<PagedResult<ClientSummary>> {
    const query = new URLSearchParams()

    if (params.search?.trim()) {
        query.set('search', params.search.trim())
    }

    query.set('page', String(params.page ?? 1))
    query.set('pageSize', String(params.pageSize ?? 20))

    return client.get<PagedResult<ClientSummary>>(`/clients?${query.toString()}`, { signal })
}

export function getClient(client: ApiClient, clientId: string, signal?: AbortSignal): Promise<Client> {
    return client.get<Client>(`/clients/${encodeURIComponent(clientId)}`, { signal })
}

export function createClient(client: ApiClient, input: ClientInput): Promise<Client> {
    return client.post<Client>('/clients', { body: input })
}

export function updateClient(client: ApiClient, clientId: string, input: ClientInput): Promise<Client> {
    return client.put<Client>(`/clients/${encodeURIComponent(clientId)}`, { body: input })
}