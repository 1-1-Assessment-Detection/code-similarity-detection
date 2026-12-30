import { AlertDialog } from 'radix-ui'
import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { Button } from './Button'
import styles from './ConfirmDialog.module.css'
import { Icon, type IconName } from './Icon'

type ConfirmDialogProps = {
  icon: IconName
  title: string
  description: string
  confirmLabel: string
  /** Việc gây gián đoạn hoặc không quay lại được: biểu tượng và nút chuyển đỏ. */
  danger?: boolean
  onConfirm: () => void
  onClose: () => void
  /** Phần chọn thêm nằm giữa câu giải thích và nút. */
  children?: ReactNode
}

/** Hộp thoại hỏi lại trước khi làm. Có mặt trên cây component là đang mở. */
export function ConfirmDialog({
  icon,
  title,
  description,
  confirmLabel,
  danger,
  onConfirm,
  onClose,
  children,
}: ConfirmDialogProps) {
  return (
    <AlertDialog.Root open onOpenChange={onClose}>
      <AlertDialog.Portal>
        <AlertDialog.Overlay className={styles.overlay} />
        <AlertDialog.Content className={styles.dialog}>
          <span className={cx(styles.icon, danger && styles.danger)}>
            <Icon name={icon} size={20} />
          </span>
          <div className={styles.text}>
            <AlertDialog.Title className={styles.title}>{title}</AlertDialog.Title>
            <AlertDialog.Description className={styles.description}>
              {description}
            </AlertDialog.Description>
          </div>
          {children}
          <div className={styles.actions}>
            <AlertDialog.Cancel asChild>
              <Button variant="secondary">Hủy</Button>
            </AlertDialog.Cancel>
            <AlertDialog.Action asChild>
              <Button variant={danger ? 'danger' : 'primary'} onClick={onConfirm}>
                {confirmLabel}
              </Button>
            </AlertDialog.Action>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}
