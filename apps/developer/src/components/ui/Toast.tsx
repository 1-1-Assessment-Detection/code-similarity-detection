import { Toast as RadixToast } from 'radix-ui'
import type { ReactNode } from 'react'
import { Icon } from './Icon'
import styles from './Toast.module.css'

/** Đặt một lần ở gốc ứng dụng. */
export function ToastProvider({ children }: { children: ReactNode }) {
  return (
    <RadixToast.Provider label="Thông báo" swipeDirection="down">
      {children}
      <RadixToast.Viewport label="Thông báo ({hotkey})" className={styles.viewport} />
    </RadixToast.Provider>
  )
}

type ToastProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  message: string
}

/** Figma mới chỉ có toast báo thành công. */
export function Toast({ open, onOpenChange, message }: ToastProps) {
  return (
    <RadixToast.Root open={open} onOpenChange={onOpenChange} className={styles.toast}>
      <Icon name="circle-check" size={20} />
      <RadixToast.Description className={styles.message}>{message}</RadixToast.Description>
      <RadixToast.Close className={styles.close} aria-label="Đóng thông báo">
        <Icon name="x" />
      </RadixToast.Close>
    </RadixToast.Root>
  )
}
