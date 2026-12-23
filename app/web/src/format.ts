// Hàm định dạng dùng chung (không phụ thuộc React, test bằng node --test).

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
