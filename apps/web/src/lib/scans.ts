import { ApiError, NO_RESPONSE, request, requestFile, toApiError } from './api'

const PATH = 'similarity/analyze'
const MAX_PAGE_SIZE = 100

export type CodeRange = {
  start_line: number
  start_column: number
  end_line: number
  end_column: number
}

export type ScanPair = {
  submission_a: string
  submission_b: string
  /** Từ 0 đến 100, giống a_in_b và b_in_a. */
  similarity: number
  a_in_b: number
  b_in_a: number
  segments_a: CodeRange[]
  segments_b: CodeRange[]
  ai_status: 'skipped' | 'pending' | 'done' | 'failed'
  risk_level: 'low' | 'medium' | 'high' | null
  /** Phần trăm chép do AI tự chấm, từ 0 đến 100. null khi AI chưa chấm phần trăm. */
  ai_score: number | null
  ai_explanation: string | null
}

type ScanStatus = 'processing' | 'done' | 'failed'

export type Scan = {
  scan_id: string
  name: string
  status: ScanStatus
  language: 'python' | 'cpp'
  created_at: string
  submission_count: number
  pairs: ScanPair[]
  skipped: { submission: string; reason: string }[]
  warnings: string[]
  ai_pending: number
}

export type ScanListItem = Pick<
  Scan,
  'scan_id' | 'name' | 'status' | 'language' | 'created_at' | 'submission_count'
>
type ScanList = { total: number; items: ScanListItem[] }

export type CompareFile = {
  name: string
  code: string
  segments: CodeRange[]
  ai_lines: { from_line: number; to_line: number }[] | null
}
export type Comparison = {
  similarity: number
  a_in_b: number
  b_in_a: number
  a: CompareFile
  b: CompareFile
}

const listPage = (page: number, size: number) =>
  request<ScanList>(`${PATH}?page=${page}&page_size=${size}`)

export const scansApi = {
  /** min_similarity=0 để có đủ mọi cặp, ngưỡng do người xem tự chỉnh trên trang. */
  get: (id: string) => request<Scan>(`${PATH}/${encodeURIComponent(id)}?min_similarity=0`),

  /** Mở thử mà không gửi cookie: ai cũng xem được thì máy chủ vẫn trả kết quả. */
  async isPublic(id: string) {
    const response = await fetch(`/api/v1/${PATH}/${encodeURIComponent(id)}`, {
      credentials: 'omit',
    })
    if (response.ok) return true
    if (response.status === 404) return false
    throw toApiError(null)
  },

  compare: (id: string, a: string, b: string) =>
    request<Comparison>(
      `${PATH}/${encodeURIComponent(id)}/compare?${new URLSearchParams({ a, b })}`,
    ),

  /** Tệp ZIP gốc đã gửi lên khi quét. */
  zip: (id: string) => requestFile(`${PATH}/${encodeURIComponent(id)}/zip`),

  async list(page: number, size: number | 'all'): Promise<ScanList> {
    if (size !== 'all') return listPage(page, size)
    const first = await listPage(1, MAX_PAGE_SIZE)
    const items = [...first.items]
    for (let next = 2; items.length < first.total; next++) {
      const more = await listPage(next, MAX_PAGE_SIZE)
      if (more.items.length === 0) break
      items.push(...more.items)
    }
    return { total: first.total, items }
  },

  /** Backend trả lời khi đã quét xong. Dùng XHR vì fetch không báo được lúc gửi xong tệp. */
  create(file: File, name: string, onUploaded: () => void) {
    return new Promise<Scan>((resolve, reject) => {
      const form = new FormData()
      // Backend lấy tên tệp làm tên lượt quét.
      form.append('file', file, `${name.replace(/[/\\]/g, '-')}.zip`)
      form.append('min_similarity', '0')

      const xhr = new XMLHttpRequest()
      xhr.open('POST', `/api/v1/${PATH}`)
      xhr.responseType = 'json'
      xhr.upload.onload = onUploaded
      xhr.onerror = () => reject(new ApiError('no_response', NO_RESPONSE))
      xhr.onload = () => {
        const body: unknown = xhr.response
        if (xhr.status === 200 && body) resolve(body as Scan)
        else reject(toApiError(body))
      }
      xhr.send(form)
    })
  },
}
