import { useId } from 'react'
import { Banner } from '../ui/Banner'
import { StatusChip } from '../ui/Badges'
import { Button } from '../ui/Button'
import { Dialog } from '../ui/Dialog'
import { Icon } from '../ui/Icon'
import fieldStyles from '../ui/Field.module.css'
import styles from './ScanDialogs.module.css'

type OpenProps = { open: boolean; onOpenChange: (open: boolean) => void }

type ScanDetailDialogProps = OpenProps & {
  name: string
  time: string
  state: 'done' | 'scanning' | 'failed'
  downloading?: boolean
  onDelete: () => void
  onShare: () => void
  onDownload: () => void
  onViewResult: () => void
  onRescan: () => void
}

const messages = {
  done: { tone: 'success', text: 'Lượt quét đã hoàn tất.' },
  scanning: { tone: 'progress', text: 'Đang quét. Bạn có thể đóng hộp này, lượt quét vẫn chạy.' },
  failed: { tone: 'error', text: 'Máy chủ gặp lỗi khi xử lý bài nộp.' },
} as const

export function ScanDetailDialog({
  name,
  time,
  state,
  downloading = false,
  onDelete,
  onShare,
  onDownload,
  onViewResult,
  onRescan,
  ...openProps
}: ScanDetailDialogProps) {
  const { tone, text } = messages[state]
  return (
    <Dialog
      {...openProps}
      size="lg"
      title={name}
      footer={
        <div className={styles.footer}>
          <div className={styles.actions}>
            <Button variant="text-danger" icon="trash-2" onClick={onDelete}>
              Xóa
            </Button>
            <Button variant="text" icon="share-2" disabled={state !== 'done'} onClick={onShare}>
              Chia sẻ
            </Button>
            <Button
              variant="text"
              icon={downloading ? 'loader-circle' : 'download'}
              disabled={state !== 'done' || downloading}
              onClick={onDownload}
            >
              Tải tệp ZIP
            </Button>
          </div>
          {state === 'failed' ? (
            <Button variant="secondary" onClick={onRescan}>
              Quét lại
            </Button>
          ) : (
            <Button variant="success" disabled={state === 'scanning'} onClick={onViewResult}>
              Xem kết quả
            </Button>
          )}
        </div>
      }
    >
      <p className={styles.meta}>
        <Icon name="clock" size={20} thin />
        <span className="visually-hidden">Thời gian: </span>
        {time}
      </p>
      <p className={styles.meta}>
        <Icon name="activity" size={20} thin />
        <span className="visually-hidden">Trạng thái: </span>
        <StatusChip state={state} />
      </p>
      <Banner tone={tone}>{text}</Banner>
    </Dialog>
  )
}

type ShareDialogProps = OpenProps & { name: string; url: string; onCopy: () => void }

export function ShareDialog({ name, url, onCopy, ...openProps }: ShareDialogProps) {
  const id = useId()
  return (
    <Dialog
      {...openProps}
      title={`Chia sẻ: ${name}`}
      plainFooter
      footer={
        <div className={styles.shareFooter}>
          <Button onClick={onCopy}>Sao chép liên kết</Button>
        </div>
      }
    >
      <Banner tone="info">Bất kỳ ai có liên kết này đều xem được kết quả của lượt quét.</Banner>
      <p className={styles.shareText}>Gửi liên kết sau để chia sẻ báo cáo với người khác:</p>
      <div className={fieldStyles.field}>
        <label htmlFor={id} className={styles.shareLabel}>
          Liên kết chia sẻ
        </label>
        <input
          id={id}
          readOnly
          value={url}
          className={`${fieldStyles.input} ${styles.shareInput}`}
          onFocus={(event) => event.target.select()}
        />
      </div>
    </Dialog>
  )
}
