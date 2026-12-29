import { Button } from './Button'
import { Dialog } from './Dialog'
import styles from './NoticeDialog.module.css'

type NoticeDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  children: string
}

/** Báo một việc chưa làm được, chỉ có nút đóng. */
export function NoticeDialog({ open, onOpenChange, title, children }: NoticeDialogProps) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={title}
      plainFooter
      footer={
        <div className={styles.footer}>
          <Button onClick={() => onOpenChange(false)}>Đã hiểu</Button>
        </div>
      }
    >
      <p className={styles.text}>{children}</p>
    </Dialog>
  )
}
