import { AlertDialog, Dialog as RadixDialog } from 'radix-ui'
import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { Button } from './Button'
import styles from './Dialog.module.css'
import { Icon } from './Icon'
import { IconButton } from './IconButton'

type OpenProps = { open: boolean; onOpenChange: (open: boolean) => void }

type DialogProps = OpenProps & {
  title: string
  size?: 'md' | 'lg'
  children: ReactNode
  footer: ReactNode
  /** Bỏ đường kẻ phía trên chân. */
  plainFooter?: boolean
}

/** Hộp thoại có tiêu đề, nút đóng, thân và chân. */
export function Dialog({
  open,
  onOpenChange,
  title,
  size = 'md',
  children,
  footer,
  plainFooter,
}: DialogProps) {
  return (
    <RadixDialog.Root open={open} onOpenChange={onOpenChange}>
      <RadixDialog.Portal>
        <RadixDialog.Overlay className={styles.overlay} />
        <RadixDialog.Content
          aria-describedby={undefined}
          className={cx(styles.position, styles.panel, styles[size])}
        >
          <header className={styles.header}>
            <RadixDialog.Title className={styles.title}>{title}</RadixDialog.Title>
            <RadixDialog.Close asChild>
              <IconButton
                icon="x"
                label="Đóng"
                tone="strong"
                iconSize={20}
                thin
                className={styles.close}
              />
            </RadixDialog.Close>
          </header>
          <div className={styles.body}>{children}</div>
          <footer className={cx(!plainFooter && styles.footer)}>{footer}</footer>
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  )
}

type ConfirmDialogProps = OpenProps & {
  title: string
  description: string
  confirmLabel: string
  cancelLabel?: string
  onConfirm: () => void
}

/** Hỏi lại trước một thao tác xóa. Không đóng khi bấm ra ngoài. */
export function ConfirmDialog({
  open,
  onOpenChange,
  title,
  description,
  confirmLabel,
  cancelLabel = 'Hủy',
  onConfirm,
}: ConfirmDialogProps) {
  return (
    <AlertDialog.Root open={open} onOpenChange={onOpenChange}>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className={styles.overlay} />
        <AlertDialog.Content className={cx(styles.position, styles.confirm)}>
          <span className={styles.confirmIcon}>
            <Icon name="trash-2" size={20} />
          </span>
          <div className={styles.confirmText}>
            <AlertDialog.Title className={styles.title}>{title}</AlertDialog.Title>
            <AlertDialog.Description className={styles.description}>
              {description}
            </AlertDialog.Description>
          </div>
          <div className={styles.confirmActions}>
            <AlertDialog.Cancel asChild>
              <Button variant="secondary">{cancelLabel}</Button>
            </AlertDialog.Cancel>
            <AlertDialog.Action asChild>
              <Button variant="danger" onClick={onConfirm}>
                {confirmLabel}
              </Button>
            </AlertDialog.Action>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}
