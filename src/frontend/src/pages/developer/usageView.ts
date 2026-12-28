// Chuyển số liệu /api/v1/portal/usage sang dạng biểu đồ và CSV (không phụ thuộc React, test bằng node --test).
import type { Usage } from './portalApi.ts'

// key, type: đếm yêu cầu; token: token AI của từng khóa
export type Mode = 'type' | 'key' | 'token'

export interface Column { start: string; label: string; total: number; values: Record<string, number> }

// Mốc start dạng 2026-12-24T09:00:00+07:00, đã là giờ Việt Nam: theo giờ -> "09:00", theo ngày -> "24/12"
export function columnsOf(usage: Usage, mode: Mode): Column[] {
  return usage.series.map(b => {
    const label = usage.bucket === 'hour' ? b.start.slice(11, 16) : `${b.start.slice(8, 10)}/${b.start.slice(5, 7)}`
    let values = mode === 'token' ? b.tokens_by_key : b.by_key
    const total = Object.values(values).reduce((n, v) => n + v, 0)
    if (mode === 'type') {
      values = { post: 0, get: 0 }
      for (const [endpoint, n] of Object.entries(b.by_endpoint)) values[endpoint.startsWith('POST') ? 'post' : 'get'] += n
    }
    return { start: b.start, label, total, values }
  })
}

// Đỉnh trục cho số lớn: 1, 2, 4 hoặc 10 lần lũy thừa của 10, tối thiểu 100
export function roundMax(peak: number): number {
  let unit = 100
  while (unit * 10 < peak) unit *= 10
  return unit * ([1, 2, 4, 10].find((n) => unit * n >= peak) ?? 10)
}

// order: thứ tự cố định của mọi khóa (cũ trước, kể cả khóa đã thu hồi), nên màu đi theo khóa,
// không đổi khi lọc bớt khóa hay tạo khóa mới. Vị trí vượt bảng màu lấy màu còn trống.
export function assignColors(shown: string[], order: string[], palette: string[]): Record<string, string> {
  const colors: Record<string, string> = {}
  const used = new Set<string>()
  for (const id of shown) {
    const i = order.indexOf(id)
    if (i >= 0 && i < palette.length) { colors[id] = palette[i]; used.add(palette[i]) }
  }
  const free = palette.filter(c => !used.has(c))
  for (const id of shown) if (!colors[id]) colors[id] = free.shift() ?? palette[palette.length - 1]
  return colors
}

// Mỗi mốc thời gian × khóa có yêu cầu hoặc token một dòng
export function csvOf(usage: Usage, keyNames: Record<string, string>): string {
  // Ô bắt đầu bằng = + - @ bị Excel coi là công thức (tên khóa do người dùng đặt)
  const cell = (raw: string) => {
    const s = /^[=+\-@\t\r]/.test(raw) ? `'${raw}` : raw
    return /[",\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
  }
  const lines = ['Mốc thời gian,Khóa,Số yêu cầu,Token AI']
  for (const b of usage.series) {
    const at = usage.bucket === 'day' ? b.start.slice(0, 10) : b.start.slice(0, 16).replace('T', ' ')
    for (const key of new Set([...Object.keys(b.by_key), ...Object.keys(b.tokens_by_key)])) {
      const [requests, tokens] = [b.by_key[key] ?? 0, b.tokens_by_key[key] ?? 0]
      if (requests || tokens) lines.push(`${at},${cell(keyNames[key] ?? key)},${requests},${tokens}`)
    }
  }
  return lines.join('\r\n')
}

// Tìm theo tên, không phân biệt hoa thường và dấu tiếng Việt
const plain = (s: string) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/gi, 'd').toLowerCase()
export const matches = (text: string, search: string) => plain(text).includes(plain(search.trim()))

// Chú thích khi rê chuột: chỉ các chuỗi có số liệu, nhiều trước; quá limit thì gộp phần còn lại vào rest
export function topOf<T extends { id: string }>(series: T[], values: Record<string, number>, limit: number) {
  const rows = series.map((s) => ({ ...s, value: values[s.id] ?? 0 })).filter((s) => s.value > 0).sort((a, b) => b.value - a.value)
  const rest = rows.slice(limit)
  return { rows: rows.slice(0, limit), rest: { count: rest.length, value: rest.reduce((n, r) => n + r.value, 0) } }
}

// Mã theo dõi dài 32 ký tự: hiện 8 đầu … 8 cuối
export function shortId(publicId: string): string {
  return publicId.length <= 16 ? publicId : `${publicId.slice(0, 8)}…${publicId.slice(-8)}`
}

// Ngày theo giờ Việt Nam, dạng YYYY-MM-DD; null -> "—"
export function formatDate(iso: string | null): string {
  if (!iso) return '—'
  return new Date(new Date(iso).getTime() + 7 * 60 * 60 * 1000).toISOString().slice(0, 10)
}

// Giờ Việt Nam cho nhật ký, dạng "24/12 09:05:03"
export function formatTime(iso: string): string {
  const s = new Date(new Date(iso).getTime() + 7 * 60 * 60 * 1000).toISOString()
  return `${s.slice(8, 10)}/${s.slice(5, 7)} ${s.slice(11, 19)}`
}

const statusTexts: Record<number, string> = {
  200: 'Thành công', 202: 'Đã tiếp nhận', 400: 'Dữ liệu sai', 404: 'Không tìm thấy lượt quét',
  413: 'Quá 20 MB', 415: 'Sai kiểu nội dung', 500: 'Lỗi máy chủ',
}
export const statusText = (code: number) => statusTexts[code] ?? (code >= 200 && code < 300 ? 'Thành công' : 'Lỗi')
