import { cx } from '../../lib/cx'
import styles from './UsageBar.module.css'

type UsageBarProps = {
  text: string
  /** Phần đã dùng, từ 0 đến 1. */
  ratio: number
  high?: boolean
}

/** Con số và thanh mức dùng bên dưới. Thanh chỉ minh họa lại con số. */
export function UsageBar({ text, ratio, high }: UsageBarProps) {
  return (
    <div className={styles.usage}>
      {text}
      <div className={styles.track} aria-hidden>
        {ratio > 0 && (
          <div
            className={cx(styles.fill, high && styles.high)}
            style={{ width: `${Math.min(ratio, 1) * 100}%` }}
          />
        )}
      </div>
    </div>
  )
}
