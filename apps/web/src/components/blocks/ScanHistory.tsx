import type { ReactNode } from 'react'
import { Link, type LinkProps } from 'react-router'
import { StatusChip, type ScanState } from '../ui/Badges'
import { Button } from '../ui/Button'
import { EmptyState } from '../ui/EmptyState'
import { Icon } from '../ui/Icon'
import { IconButton } from '../ui/IconButton'
import { Pagination, type PaginationProps } from './Pagination'
import styles from './ScanHistory.module.css'

export type HistoryItem = { id: string; name: string; time: string; state: ScanState }

type HistoryRowProps = {
  item: HistoryItem
  onOpen: (item: HistoryItem) => void
  onShare: (item: HistoryItem) => void
  onDelete: (item: HistoryItem) => void
  'data-force'?: 'hover' | 'focus'
}

/** Bấm vào chỗ nào trên dòng cũng mở chi tiết, trừ hai nút bên phải. Đặt trong <ul>. */
export function HistoryRow({ item, onOpen, onShare, onDelete, ...props }: HistoryRowProps) {
  return (
    <li className={styles.row} {...props}>
      <div className={styles.text}>
        <button type="button" className={styles.name} onClick={() => onOpen(item)}>
          {item.name}
        </button>
        <p className={styles.time}>{item.time}</p>
      </div>
      <StatusChip state={item.state} />
      <div className={styles.actions}>
        <IconButton
          icon="share-2"
          tone="primary"
          label={`Chia sẻ ${item.name}`}
          disabled={item.state !== 'done'}
          onClick={() => onShare(item)}
        />
        <IconButton
          icon="trash-2"
          tone="danger"
          label={`Xóa ${item.name}`}
          onClick={() => onDelete(item)}
        />
      </div>
    </li>
  )
}

function LoadingRows() {
  return (
    <div role="status" className={styles.loading}>
      <span className="visually-hidden">Đang tải lịch sử</span>
      {Array.from({ length: 5 }, (_, index) => (
        <div key={index} className={styles.skeleton} aria-hidden>
          <div className={styles.skeletonText}>
            <span className={styles.boneName} />
            <span className={styles.boneTime} />
          </div>
          <span className={styles.boneChip} />
          <div className={styles.actions}>
            <span className={styles.boneAction} />
            <span className={styles.boneAction} />
          </div>
        </div>
      ))}
    </div>
  )
}

type ScanHistoryProps = Omit<HistoryRowProps, 'item' | 'data-force'> & {
  status: 'ready' | 'loading' | 'error'
  items: HistoryItem[]
  pagination: PaginationProps
  onRetry: () => void
  /** Có giá trị thì hiện ghi chú dành cho khách, kèm liên kết đăng nhập. */
  guestLoginTo?: LinkProps['to']
}

export function ScanHistory({
  status,
  items,
  pagination,
  onRetry,
  guestLoginTo,
  ...rowActions
}: ScanHistoryProps) {
  let content: ReactNode
  if (status === 'loading') {
    content = <LoadingRows />
  } else if (status === 'error') {
    content = (
      <EmptyState
        icon="circle-alert"
        tone="error"
        title="Không tải được lịch sử"
        description="Kiểm tra kết nối mạng rồi thử lại."
        action={
          <Button variant="secondary" onClick={onRetry}>
            Thử lại
          </Button>
        }
      />
    )
  } else if (items.length === 0) {
    content = (
      <EmptyState
        icon="file-archive"
        title="Chưa có lượt quét nào"
        description="Tải tệp ZIP đầu tiên, kết quả sẽ nằm ở đây."
      />
    )
  } else {
    content = (
      <>
        <ul className={styles.list}>
          {items.map((item) => (
            <HistoryRow key={item.id} item={item} {...rowActions} />
          ))}
        </ul>
        <Pagination {...pagination} />
      </>
    )
  }

  return (
    <section className={styles.card} aria-label="Lịch sử lượt quét">
      <h2 className={styles.title}>Lịch sử lượt quét</h2>
      {guestLoginTo && (
        <p className={styles.guest}>
          <Icon name="info" />
          <span>
            Lịch sử chỉ lưu trên trình duyệt này. <Link to={guestLoginTo}>Đăng nhập</Link> để lưu vào
            tài khoản.
          </span>
        </p>
      )}
      <div className={styles.content}>{content}</div>
    </section>
  )
}
