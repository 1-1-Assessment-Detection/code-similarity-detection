import { createStore } from './store'

/** Lượt quét của khách, chỉ lưu trên trình duyệt này. */
export type GuestScan = { id: string; name: string; createdAt: string; state: 'done' | 'failed' }

const KEY = 'csd.guest-scans'

function read(): GuestScan[] {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(KEY) ?? '[]')
    return Array.isArray(saved) ? (saved as GuestScan[]) : []
  } catch {
    return []
  }
}

const store = createStore(read())

// Đọc lại trước khi ghi, để không mất lượt quét vừa thêm ở thẻ khác.
function update(change: (scans: GuestScan[]) => GuestScan[]) {
  const scans = change(read())
  try {
    localStorage.setItem(KEY, JSON.stringify(scans))
  } catch {
    // Trình duyệt chặn lưu trữ thì lịch sử chỉ còn tới khi đóng trang.
  }
  store.set(scans)
}

export const guestScans = {
  useAll: store.useValue,
  add: (scan: GuestScan) => update((scans) => [scan, ...scans]),
  remove: (id: string) => update((scans) => scans.filter((scan) => scan.id !== id)),
}
