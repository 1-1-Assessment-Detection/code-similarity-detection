import { Dialog as RadixDialog } from 'radix-ui'
import type { ReactNode, RefObject } from 'react'
import { cx } from '../../lib/cx'
import { Bevel } from './Bevel'
import styles from './Dialog.module.css'
import { IconButton } from './IconButton'

type DialogProps = {
  title: string
  description?: string
  size: 'sm' | 'md' | 'lg'
  /** Nơi đặt con trỏ khi hộp thoại vừa mở. */
  initialFocus: RefObject<HTMLElement | null>
  /** Bấm ra ngoài không đóng, dùng khi đóng nhầm sẽ mất thông tin hoặc cần trả lời rõ ràng. */
  persistent?: boolean
  /** Đang chờ máy chủ: tạm không cho đóng. */
  busy?: boolean
  onClose: () => void
  children: ReactNode
}

/** Hộp thoại vát góc. Có mặt trên cây component là đang mở. */
export function Dialog({
  title,
  description,
  size,
  initialFocus,
  persistent,
  busy,
  onClose,
  children,
}: DialogProps) {
  return (
    <RadixDialog.Root open onOpenChange={() => !busy && onClose()}>
      <RadixDialog.Portal>
        <RadixDialog.Overlay className={styles.overlay} />
        <RadixDialog.Content
          className={cx(styles.position, styles[size])}
          {...(!description && { 'aria-describedby': undefined })}
          onOpenAutoFocus={(event) => {
            event.preventDefault()
            initialFocus.current?.focus()
          }}
          onInteractOutside={(event) => {
            if (persistent) event.preventDefault()
          }}
        >
          <Bevel>
            <div className={styles.content}>
              <header className={styles.header}>
                <RadixDialog.Title className={styles.title}>{title}</RadixDialog.Title>
                <RadixDialog.Close asChild>
                  <IconButton
                    icon="x"
                    label="Đóng"
                    iconSize={20}
                    disabled={busy}
                    className={styles.close}
                  />
                </RadixDialog.Close>
              </header>
              {description && (
                <RadixDialog.Description className={styles.description}>
                  {description}
                </RadixDialog.Description>
              )}
              {children}
            </div>
          </Bevel>
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  )
}

export function DialogActions({ children }: { children: ReactNode }) {
  return <div className={styles.actions}>{children}</div>
}
