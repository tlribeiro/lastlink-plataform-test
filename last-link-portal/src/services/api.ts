import axios from 'axios'
import type { LoginRequest, LoginResponse } from '../types'

const identityBaseURL =
  import.meta.env.VITE_IDENTITY_API_URL ?? 'http://localhost:5029/api/v1'

const receivablesBaseURL =
  import.meta.env.VITE_RECEIVABLES_API_URL ?? 'http://localhost:5028/api/v1'

function createApiInstance(baseURL: string) {
  const instance = axios.create({ baseURL })

  instance.interceptors.request.use((config) => {
    const token = localStorage.getItem('token')
    if (token) {
      config.headers.Authorization = `Bearer ${token}`
    }
    return config
  })

  return instance
}

export const identityApi = createApiInstance(identityBaseURL)
export const receivablesApi = createApiInstance(receivablesBaseURL)

export async function login(data: LoginRequest): Promise<LoginResponse> {
  const response = await identityApi.post<LoginResponse>('/auth/login', data)
  return response.data
}

export interface BalanceSummary {
  available_balance: number
  pending_balance: number
  blocked_balance: number
  total_balance: number
}

export interface AdvanceSummary {
  pending_count: number
  approved_count: number
  rejected_count: number
  cancelled_count: number
  total_count: number
  total_gross_amount: number
  total_net_amount: number
  total_fee_amount: number
}

export async function getBalanceSummary(): Promise<BalanceSummary> {
  const response = await receivablesApi.get<BalanceSummary>('/balance/summary')
  return response.data
}

export async function getAdvanceSummary(): Promise<AdvanceSummary> {
  const response = await receivablesApi.get<AdvanceSummary>('/advance/summary')
  return response.data
}

export interface UsersSummary {
  total_users: number
  total_creators: number
  total_admins: number
}

export async function getUsersSummary(): Promise<UsersSummary> {
  const response = await identityApi.get<UsersSummary>('/users/summary')
  return response.data
}

export interface PagedResponse<T> {
  items: T[]
  page: number
  page_size: number
  total_count: number
  total_pages: number
}

export interface UserItem {
  id: string
  name: string
  email: string
  role: string
  created_at: string
  updated_at: string | null
}

export async function getUsers(params: {
  role?: string
  name?: string
  page?: number
  page_size?: number
}): Promise<PagedResponse<UserItem>> {
  const response = await identityApi.get<PagedResponse<UserItem>>('/users', { params })
  return response.data
}

export async function getUserById(id: string): Promise<UserItem> {
  const response = await identityApi.get<UserItem>(`/users/${id}`)
  return response.data
}

export interface CreatorTax {
  creator_id: string
  creator_name: string
  advance_fee_percentage: number
  sale_fee_percentage: number
}

export async function getCreatorTax(creatorId: string): Promise<CreatorTax> {
  const response = await receivablesApi.get<CreatorTax>(`/tax/${creatorId}`)
  return response.data
}

export async function getCreatorBalance(creatorId: string): Promise<BalanceSummary> {
  const response = await receivablesApi.get<BalanceSummary>(`/balance/summary`)
  return response.data
}

export interface AdvanceItem {
  id: string
  creator_id: string
  creator_name: string | null
  gross_amount: number
  fee_percentage: number
  fee_amount: number
  net_amount: number
  status: string
  rejection_reason: string | null
  cancellation_reason: string | null
  released_at: string | null
  created_at: string
}

export async function getAdvances(params: {
  creator_id?: string
  status?: string
  amount_min?: number
  amount_max?: number
  date_from?: string
  date_to?: string
  page?: number
  page_size?: number
  sort_by?: string
  sort_direction?: string
}): Promise<PagedResponse<AdvanceItem>> {
  const response = await receivablesApi.get<PagedResponse<AdvanceItem>>('/advance', { params })
  return response.data
}

export async function getAdvanceHistories(advanceId: string) {
  const response = await receivablesApi.get<Array<{
    id: string
    action: string
    user_id: string
    user_type: string
    note: string | null
    created_at: string
  }>>(`/advance/${advanceId}/histories`)
  return response.data
}

export async function createAdvance(creatorId: string, amount: number): Promise<AdvanceItem> {
  const response = await receivablesApi.post<AdvanceItem>('/advance', {
    creator_id: creatorId,
    amount,
  })
  return response.data
}

export async function simulateAdvance(amount: number): Promise<AdvanceItem> {
  const response = await receivablesApi.get<AdvanceItem>('/advance/simulate', {
    params: { amount },
  })
  return response.data
}

export async function syncUsers(): Promise<{ synced: number; message: string }> {
  const response = await identityApi.post<{ synced: number; message: string }>('/users/sync')
  return response.data
}

export async function addPendingBalance(creatorId: string, creatorName: string, amount: number): Promise<unknown> {
  const response = await receivablesApi.post('/balance', {
    creator_id: creatorId,
    creator_name: creatorName,
    pending_balance: amount,
  })
  return response.data
}

export async function approveAdvance(advanceId: string): Promise<AdvanceItem> {
  const response = await receivablesApi.post<AdvanceItem>(`/advance/${advanceId}/approve`)
  return response.data
}

export async function rejectAdvance(advanceId: string, reason: string): Promise<AdvanceItem> {
  const response = await receivablesApi.post<AdvanceItem>(`/advance/${advanceId}/reject`, { reason })
  return response.data
}

export async function cancelAdvance(advanceId: string, reason: string): Promise<AdvanceItem> {
  const response = await receivablesApi.post<AdvanceItem>(`/advance/${advanceId}/cancel`, { reason })
  return response.data
}

export interface TransactionItem {
  id: string
  creator_id: string
  type: string
  amount: number
  fee_percentage: number | null
  fee_amount: number | null
  net_amount: number | null
  description: string
  reference_type: string | null
  reference_id: string | null
  created_at: string
}

export async function getTransactions(creatorId: string, params: {
  type?: string
  date_from?: string
  date_to?: string
  page?: number
  page_size?: number
  sort_direction?: string
}): Promise<PagedResponse<TransactionItem>> {
  const response = await receivablesApi.get<PagedResponse<TransactionItem>>(
    `/balance/${creatorId}/transactions`, { params })
  return response.data
}
