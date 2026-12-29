import { cx } from '../../lib/cx'
import { Icon } from './Icon'
import styles from './ScanStep.module.css'

type ScanStepProps = {
  number: number
  label: string
  state: 'done' | 'active' | 'pending'
  /** Chỉ hiện khi bước đang chạy. Khung hẹp thì chỉ còn vòng xoay. */
  note?: string
}

const stateLabels = { done: 'đã xong', active: 'đang chạy', pending: 'chưa tới' } as const

/** Đặt trong <ol>. Đường nối tự ẩn ở bước cuối. */
export function ScanStep({ number, label, state, note }: ScanStepProps) {
  return (
    <li className={cx(styles.step, styles[state])} aria-current={state === 'active' ? 'step' : undefined}>
      <span className={styles.mark} aria-hidden>
        {state === 'done' ? <Icon name="check" size={14} /> : number}
      </span>
      <span className={styles.label}>
        {label}
        <span className="visually-hidden">, {stateLabels[state]}</span>
      </span>
      {state === 'active' && (
        <span className={styles.note}>
          <Icon name="loader-circle" size={16} thin />
          {note && <span className={styles.noteText}>{note}</span>}
        </span>
      )}
    </li>
  )
}
