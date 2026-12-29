import { useState, type ReactNode } from 'react'
import { CopyContext } from '../../lib/copy'
import { Toast, ToastProvider } from './Toast'

/** Đặt một lần ở gốc ứng dụng. */
export function CopyProvider({ children }: { children: ReactNode }) {
  // Mỗi lần sao chép là một thông báo mới, để thời gian hiện được tính lại từ đầu.
  const [count, setCount] = useState(0)
  const [open, setOpen] = useState(false)

  async function copy(text: string) {
    await navigator.clipboard.writeText(text)
    setCount((current) => current + 1)
    setOpen(true)
  }

  return (
    <ToastProvider>
      <CopyContext value={(text) => void copy(text)}>{children}</CopyContext>
      <Toast key={count} open={open} onOpenChange={setOpen} message="Đã sao chép" />
    </ToastProvider>
  )
}
