import { Fragment } from 'react'
import { cx } from '../../lib/cx'
import { Icon } from './Icon'
import styles from './Steps.module.css'

type StepsProps = {
  label: string
  steps: string[]
  /** Vị trí bước đang làm, tính từ 0. Bằng số bước nghĩa là đã xong hết. */
  current: number
}

export function Steps({ label, steps, current }: StepsProps) {
  return (
    <ol className={styles.steps} aria-label={label}>
      {steps.map((step, index) => (
        <Fragment key={step}>
          {index > 0 && <li aria-hidden className={styles.line} />}
          <li
            className={cx(
              styles.step,
              index < current && styles.done,
              index === current && styles.current,
            )}
            aria-current={index === current ? 'step' : undefined}
          >
            <span className={styles.mark}>
              {index < current ? <Icon name="check" size={14} /> : index + 1}
            </span>
            <span className={styles.name}>{step}</span>
            {index < current && <span className="visually-hidden">(đã xong)</span>}
          </li>
        </Fragment>
      ))}
    </ol>
  )
}
