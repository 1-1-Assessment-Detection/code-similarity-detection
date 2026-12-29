import { request, requestFile } from './api'

export type UsageRange = 'today' | '7d' | '30d'

export type UsageFilter = {
  range: UsageRange
  /** Bỏ trống = mọi khóa. */
  keyId?: string
}

export type UsageBucket = {
  /** Đã là giờ Việt Nam, ví dụ "2026-12-24T06:00:00+07:00". */
  start: string
  /** Mã khóa -> số yêu cầu. */
  by_key: Record<string, number>
  /** Endpoint -> số yêu cầu. */
  by_endpoint: Record<string, number>
}

export type EndpointUsage = {
  endpoint: string
  requests: number
  succeeded: number
  failed: number
}

export type Usage = {
  bucket: 'hour' | 'day'
  totals: { requests: number; submissions_processed: number; ai_tokens: number }
  /** Chỉ gồm các khóa có phát sinh trong khoảng đang xem. */
  keys: { id: string; name: string; revoked: boolean }[]
  series: UsageBucket[]
  endpoints: EndpointUsage[]
}

function query({ range, keyId }: UsageFilter) {
  const params = new URLSearchParams({ range })
  if (keyId) params.set('key_id', keyId)
  return params.toString()
}

export const usageApi = {
  get: (filter: UsageFilter) => request<Usage>('GET', `portal/usage?${query(filter)}`),

  /** Tệp CSV gồm từng lượt gọi theo bộ lọc. */
  exportCsv: (filter: UsageFilter) => requestFile(`portal/requests/export?${query(filter)}`),
}
