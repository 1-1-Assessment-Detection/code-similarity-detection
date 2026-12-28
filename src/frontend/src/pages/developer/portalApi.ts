// API quản lý khóa và mức dùng cho khu vực API (/api/v1/portal). Chưa có đăng nhập: chưa deploy công khai.
import type { OpenApiDoc } from './docsView'

const BASE = '/api/v1/portal'

export interface Project { id: string; name: string }

export interface ApiKey {
  id: string
  name: string
  project: Project
  public_id: string
  masked_key: string        // csd-7f3a•••••9c2e
  created_at: string
  last_used_at: string | null
  revoked_at: string | null
}

// secret: khóa đầy đủ, chỉ có trong phản hồi tạo khóa
export interface CreatedKey { key: ApiKey; secret: string }

export type Range = 'today' | '7d' | '30d'

export interface Usage {
  range: Range
  bucket: 'hour' | 'day'
  totals: { requests: number; submissions_processed: number; ai_tokens: number }
  keys: { id: string; name: string; revoked: boolean }[]      // id "legacy" = khóa cấu hình cũ
  series: { start: string; by_key: Record<string, number>; by_endpoint: Record<string, number>; tokens_by_key: Record<string, number> }[]
  endpoints: { endpoint: string; requests: number; succeeded: number; failed: number }[]
}

export interface RequestLog {
  items: { id: number; created_at: string; key_name: string; endpoint: string; status_code: number; ai_tokens: number | null }[]
  next: number | null       // truyền vào before để lấy trang sau
}

// Mất kết nối thì trình duyệt chỉ báo "Failed to fetch"; đổi thành câu dễ hiểu
const request = (url: string, init?: RequestInit) => fetch(url, init).catch(() => {
  throw new Error('Không kết nối được máy chủ')
})

async function call<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await request(BASE + path, {
    ...init,
    headers: init?.body ? { 'Content-Type': 'application/json' } : undefined,
  })
  if (!res.ok) {
    const body = await res.json().catch(() => null)
    throw new Error(body?.message ?? `Lỗi ${res.status}, thử lại sau.`)
  }
  return (res.status === 204 ? undefined : await res.json()) as T
}

export const listProjects = () => call<Project[]>('/projects')

// includeRevoked: kèm khóa đã thu hồi (mặc định chỉ khóa còn hiệu lực)
export function listKeys(projectId?: string, includeRevoked = false) {
  const params = new URLSearchParams()
  if (projectId) params.set('project_id', projectId)
  if (includeRevoked) params.set('include_revoked', 'true')
  return call<ApiKey[]>('/keys' + (params.size ? '?' + params : ''))
}

export const createKey = (name: string, projectId: string) =>
  call<CreatedKey>('/keys', { method: 'POST', body: JSON.stringify({ name, project_id: projectId }) })

export const renameKey = (id: string, name: string) =>
  call<ApiKey>(`/keys/${id}`, { method: 'PATCH', body: JSON.stringify({ name }) })

export const revokeKey = (id: string) => call<void>(`/keys/${id}`, { method: 'DELETE' })

export function getUsage(q: { range: Range; projectId?: string; keyId?: string }) {
  const params = new URLSearchParams({ range: q.range })
  if (q.projectId) params.set('project_id', q.projectId)
  if (q.keyId) params.set('key_id', q.keyId)
  return call<Usage>('/usage?' + params)
}

export function getRequests(q: { range: Range; keyId: string; errorsOnly: boolean; before?: number }) {
  const params = new URLSearchParams({ range: q.range, errors_only: String(q.errorsOnly) })
  if (q.keyId) params.set('key_id', q.keyId)
  if (q.before) params.set('before', String(q.before))
  return call<RequestLog>('/requests?' + params)
}

// Tài liệu OpenAPI chỉ gồm các endpoint /scans, backend tự sinh từ code
export async function getDocs(): Promise<OpenApiDoc> {
  const res = await request('/api/v1/docs/scans.json')
  if (!res.ok) throw new Error(`Lỗi ${res.status}, thử lại sau.`)
  return res.json()
}
