// Gọi API backend (đi qua proxy /api của Vite, key được gắn ở proxy).
const BASE = '/api/v1/similarity/analyze'

export interface Span { start_line: number; start_column: number; end_line: number; end_column: number }

export interface Pair {
  submission_a: string
  submission_b: string
  similarity: number
  a_in_b: number
  b_in_a: number
  segments_a: Span[]
  segments_b: Span[]
  // skipped: không gửi AI; risk_level và ai_explanation chỉ có khi done
  ai_status: 'skipped' | 'pending' | 'done' | 'failed'
  risk_level: 'low' | 'medium' | 'high' | null
  ai_explanation: string | null
}

export interface LineRange { from_line: number; to_line: number }

// Các đoạn (số dòng) AI chỉ ra. ai_explanation là câu trả lời nguyên văn (JSON) của AI;
// trả null nếu AI chưa chấm xong hoặc không phải JSON (bản giả lập).
// b: dòng bài B (prompt v3 trở đi có matched_lines_b); null nếu AI không trả, khi đó không tô bài B.
export function aiLinesOf(pair: Pair): { a: LineRange[]; b: LineRange[] | null } | null {
  if (pair.ai_status !== 'done' || !pair.ai_explanation) return null
  try {
    const json = JSON.parse(pair.ai_explanation)
    if (!Array.isArray(json.matched_lines)) return null
    return {
      a: json.matched_lines as LineRange[],
      b: Array.isArray(json.matched_lines_b) ? (json.matched_lines_b as LineRange[]) : null,
    }
  } catch {
    return null
  }
}

export interface ScanResult {
  scan_id: string
  name: string | null
  status: string
  language: string
  created_at: string
  submission_count: number
  min_similarity: number
  pairs: Pair[]
  identical_groups: { kind: 'exact' | 'renamedonly'; submissions: string[] }[]
  skipped: { submission: string; reason: string }[]
  warnings: string[]
  ai_pending: number
}

export interface ScanListItem {
  scan_id: string
  name: string | null
  status: string
  language: string
  created_at: string
  submission_count: number
}

export interface CompareResult {
  similarity: number
  a_in_b: number
  b_in_a: number
  // ai_lines: các dòng AI chỉ ra; null nếu cặp chưa được AI chấm
  a: { name: string; code: string; segments: Span[]; ai_lines: LineRange[] | null }
  b: { name: string; code: string; segments: Span[]; ai_lines: LineRange[] | null }
}

export class ApiError extends Error {
  code: string | undefined
  constructor(message: string, code?: string) {
    super(message)
    this.code = code
  }
}

export async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, init)
  if (!res.ok) {
    let message = `Lỗi ${res.status}`
    let code: string | undefined
    try {
      const body = await res.json()
      message = body.message ?? message
      code = body.error
    } catch { /* không có body */ }
    throw new ApiError(message, code)
  }
  return res.json()
}

export const uploadZip = (file: File) => {
  const form = new FormData()
  form.append('file', file)
  return request<ScanResult>(BASE, { method: 'POST', body: form })
}

export const listScans = () => request<{ items: ScanListItem[] }>(`${BASE}?page_size=10`)

export const getScan = (scanId: string, minSimilarity: number) =>
  request<ScanResult>(`${BASE}/${scanId}?min_similarity=${minSimilarity}`)

export const getCompare = (scanId: string, a: string, b: string) =>
  request<CompareResult>(`${BASE}/${scanId}/compare?a=${encodeURIComponent(a)}&b=${encodeURIComponent(b)}`)

// Mức nghi vấn theo điểm giống nhau (ngưỡng đề xuất, sẽ chỉnh theo từng đề)
export type Risk = 'critical' | 'high' | 'review'
export const REVIEW_THRESHOLD = 50
export const riskOf = (similarity: number): Risk =>
  similarity >= 85 ? 'critical' : similarity >= 70 ? 'high' : 'review'

export const formatTime = (iso: string) =>
  new Date(iso).toLocaleString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit', year: 'numeric' })

// Kết quả quét của nhóm 1.2 (API công khai), dùng cho trang báo cáo chi tiết một bài nộp
export interface ReportItem {
  submission_id: string
  student_id: string
  max_similarity: number
  matched_with_submission_id: string | null
  matched_lines: { from_line: number; to_line: number }[]
  ai_explanation: string
  risk_level: 'low' | 'medium' | 'high'
  report_url: string
}

export const getReport = (scanId: string) =>
  request<{ scan_id: string; status: string; results?: ReportItem[] }>(`/api/v1/similarity/scans/${encodeURIComponent(scanId)}`)
