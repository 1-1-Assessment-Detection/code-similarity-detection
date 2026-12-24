// Hàm định dạng dùng chung (không phụ thuộc React, test bằng node --test).
import type { Usage } from './api.ts'

const VIETNAM_OFFSET_MS = 7 * 60 * 60 * 1000

// Mã theo dõi dài 32 ký tự: hiện 8 đầu … 8 cuối
export function shortId(publicId: string): string {
  return publicId.length <= 16 ? publicId : `${publicId.slice(0, 8)}…${publicId.slice(-8)}`
}

// 96420 -> "96.420"
export function formatNumber(n: number): string {
  return Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '.')
}

// Ngày theo giờ Việt Nam, dạng YYYY-MM-DD; null -> "—"
export function formatDate(iso: string | null): string {
  if (!iso) return '—'
  return new Date(new Date(iso).getTime() + VIETNAM_OFFSET_MS).toISOString().slice(0, 10)
}

// Bảng mức dùng dạng CSV: mỗi mốc thời gian × khóa có yêu cầu một dòng
export function toCsv(usage: Usage, keyNames: Record<string, string>): string {
  // Tên bắt đầu bằng = + - @ bị Excel chạy như công thức: thêm dấu ' phía trước
  const cell = (raw: string) => {
    const s = /^[=+\-@\t\r]/.test(raw) ? `'${raw}` : raw
    return /[",\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s
  }
  const lines = ['Mốc thời gian,Khóa,Số yêu cầu']
  for (const b of usage.series) {
    // start dạng 2026-12-24T06:00:00+07:00, đã là giờ Việt Nam
    const at = usage.bucket === 'day' ? b.start.slice(0, 10) : b.start.slice(0, 16).replace('T', ' ')
    for (const [key, n] of Object.entries(b.by_key)) {
      if (n > 0) lines.push(`${at},${cell(keyNames[key] ?? key)},${n}`)
    }
  }
  return lines.join('\n')
}

interface SchemaProp { type?: string | string[]; items?: SchemaProp; $ref?: string }
interface OpenApi { components?: { schemas?: Record<string, { required?: string[]; properties?: Record<string, SchemaProp> }> } }

export interface Field { name: string; type: string; required: boolean }

// Danh sách trường của một schema trong openapi.json. Trường cho phép null coi là không bắt buộc.
export function fieldsOf(openapi: OpenApi, schemaName: string): Field[] {
  const schema = openapi.components?.schemas?.[schemaName]
  if (!schema) return []
  const typeOf = (p: SchemaProp): string => {
    if (p.$ref) return p.$ref.split('/').pop()!
    const t = [p.type ?? 'object'].flat().filter(x => x !== 'null')[0] ?? 'object'
    return t === 'array' && p.items ? `${typeOf(p.items)}[]` : t
  }
  return Object.entries(schema.properties ?? {}).map(([name, p]) => ({
    name,
    type: typeOf(p),
    required: (schema.required ?? []).includes(name) && ![p.type].flat().includes('null'),
  }))
}
