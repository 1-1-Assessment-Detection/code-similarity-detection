import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './StatusLabel.module.css'

const statuses = {
  running: { label: 'Đang chạy', icon: 'circle-check', tone: 'good' },
  restarting: { label: 'Đang khởi động lại', icon: 'loader-circle', tone: 'neutral' },
  stopped: { label: 'Đã dừng', icon: 'circle-alert', tone: 'bad' },
  'low-memory': { label: 'Sắp hết RAM', icon: 'triangle-alert', tone: 'warning' },
  active: { label: 'Đang dùng', icon: 'circle-check', tone: 'good' },
  unverified: { label: 'Chưa xác minh email', icon: 'clock', tone: 'neutral' },
  suspended: { label: 'Tạm ngưng', icon: 'pause', tone: 'bad' },
  replaced: { label: 'Đã thay bằng bản mới', icon: 'check', tone: 'muted' },
  failed: { label: 'Deploy lỗi', icon: 'circle-alert', tone: 'bad' },
} as const satisfies Record<string, { label: string; icon: IconName; tone: string }>

export type Status = keyof typeof statuses

export function StatusLabel({ status }: { status: Status }) {
  const { label, icon, tone } = statuses[status]
  return (
    <span className={cx(styles.status, styles[tone])}>
      <Icon name={icon} size={16} />
      {label}
    </span>
  )
}
