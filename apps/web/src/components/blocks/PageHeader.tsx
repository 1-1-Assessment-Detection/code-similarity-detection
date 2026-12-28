import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { ScanStatus, type ScanState } from '../ui/Badges'
import styles from './PageHeader.module.css'

type PageHeaderProps = {
  title: string
  /** lg: trang chủ. md: trang nhà phát triển. sm: tên lượt quét. */
  size?: 'lg' | 'md' | 'sm'
  description?: string
  state?: ScanState
  /** Các thông tin ngắn nằm bên phải, ví dụ mã lượt quét. */
  details?: { label: string; value: string; mono?: boolean }[]
  action?: ReactNode
}

export function PageHeader({
  title,
  size = 'lg',
  description,
  state,
  details,
  action,
}: PageHeaderProps) {
  return (
    <header className={cx(styles.header, styles[size])}>
      <div className={styles.main}>
        <div className={styles.titleRow}>
          <h1 className={styles.title}>{title}</h1>
          {state && <ScanStatus state={state} />}
        </div>
        {description && <p className={styles.description}>{description}</p>}
      </div>
      {details && (
        <dl className={styles.details}>
          {details.map((detail) => (
            <div key={detail.label} className={styles.detail}>
              <dt>{detail.label}</dt>
              <dd className={cx(detail.mono && styles.mono)}>{detail.value}</dd>
            </div>
          ))}
        </dl>
      )}
      {action}
    </header>
  )
}
