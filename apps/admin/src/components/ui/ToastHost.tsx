import { useState, type ReactNode } from 'react'
import { ToastContext } from '../../lib/toast'
import { Toast, ToastProvider } from './Toast'

/** Đặt một lần ở gốc ứng dụng. */
export function ToastHost({ children }: { children: ReactNode }) {
  // Mỗi lần gọi là một thông báo mới, để thời gian hiện được tính lại từ đầu.
  const [toast, setToast] = useState({ count: 0, message: '' })
  const [open, setOpen] = useState(false)

  function show(message: string) {
    setToast(({ count }) => ({ count: count + 1, message }))
    setOpen(true)
  }

  return (
    <ToastProvider>
      <ToastContext value={show}>{children}</ToastContext>
      <Toast key={toast.count} open={open} onOpenChange={setOpen} message={toast.message} />
    </ToastProvider>
  )
}
