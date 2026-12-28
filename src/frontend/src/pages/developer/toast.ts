// Thông báo nổi dùng chung cho khu vực API: gọi toast(...) ở đâu cũng được, <Toaster /> lo phần hiện
export type Toast = { id: number; text: string; kind: 'ok' | 'error'; leaving?: boolean }

let toasts: Toast[] = []
let nextId = 1
const listeners = new Set<() => void>()

const update = (next: Toast[]) => {
  toasts = next
  listeners.forEach((l) => l())
}

export const getToasts = () => toasts

export const onToasts = (listener: () => void) => {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

// Đánh dấu để chạy hiệu ứng đóng (khớp dev-leave trong developer.css), xong mới bỏ hẳn
export function dismissToast(id: number) {
  if (!toasts.some((t) => t.id === id && !t.leaving)) return
  update(toasts.map((t) => (t.id === id ? { ...t, leaving: true } : t)))
  setTimeout(() => update(toasts.filter((t) => t.id !== id)), 200)
}

export function toast(text: string, kind: Toast['kind'] = 'ok') {
  const id = nextId++
  // Cùng nội dung thì thay cái cũ (vd mất mạng làm nhiều phần cùng lỗi); giữ tối đa 3 cái
  update([...toasts.filter((t) => t.text !== text), { id, text, kind }].slice(-3))
  // Lỗi hiện lâu hơn để kịp đọc
  setTimeout(() => dismissToast(id), kind === 'error' ? 6000 : 2500)
}
