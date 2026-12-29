import { cx } from '../../lib/cx'
import styles from './Badges.module.css'
import { Icon, type IconName } from './Icon'

export type RiskLevel = 'critical' | 'high' | 'review' | 'low'
export type ScanState = 'waiting' | 'scanning' | 'done' | 'failed'

const risks: Record<RiskLevel, { label: string; icon: IconName }> = {
  critical: { label: 'Rất cao', icon: 'circle-alert' },
  high: { label: 'Cao', icon: 'triangle-alert' },
  review: { label: 'Cần xem', icon: 'eye' },
  low: { label: 'Thấp', icon: 'circle-check' },
}

const scanStates: Record<ScanState, { label: string; icon: IconName }> = {
  waiting: { label: 'Đang chờ', icon: 'clock' },
  scanning: { label: 'Đang quét', icon: 'loader-circle' },
  done: { label: 'Hoàn tất', icon: 'circle-check' },
  failed: { label: 'Thất bại', icon: 'circle-alert' },
}

export function RiskBadge({ level }: { level: RiskLevel }) {
  const { label, icon } = risks[level]
  return (
    <span className={cx(styles.risk, styles[level])}>
      <Icon name={icon} size={14} thin />
      {label}
    </span>
  )
}

export function ScanStatus({ state }: { state: ScanState }) {
  const { label, icon } = scanStates[state]
  return (
    <span className={cx(styles.status, styles[state])}>
      <Icon name={icon} size={16} />
      {label}
    </span>
  )
}

/** Trạng thái quét có nền màu, dùng trong danh sách và hộp thoại. */
export function StatusChip({ state }: { state: ScanState }) {
  return (
    <span className={cx(styles.chip, styles[`${state}Chip`])}>
      <ScanStatus state={state} />
    </span>
  )
}

export function SubmissionChip({ code }: { code: string }) {
  return <span className={styles.submission}>{code}</span>
}

const percent = new Intl.NumberFormat('vi-VN', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
})

type SimilarityScoreProps = {
  /** Từ 0 đến 1. */
  value: number
  /** Quyết định màu. Component không tự đặt ngưỡng. */
  level: RiskLevel
  variant?: 'pill' | 'bar' | 'bar-short'
}

export function SimilarityScore({ value, level, variant = 'bar' }: SimilarityScoreProps) {
  const text = percent.format(value)
  if (variant === 'pill') return <span className={cx(styles.pill, styles[`${level}Fill`])}>{text}</span>
  return (
    <span className={styles.score}>
      <span className={styles.scoreValue}>{text}</span>
      <span className={cx(styles.track, variant === 'bar-short' && styles.trackShort)} aria-hidden>
        <span className={cx(styles.bar, styles[`${level}Fill`])} style={{ width: `${value * 100}%` }} />
      </span>
    </span>
  )
}
