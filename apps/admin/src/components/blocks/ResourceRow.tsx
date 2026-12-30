import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { formatNumber } from '../../lib/format'
import { isNearLimit, type Resource } from '../../lib/types'
import styles from './ResourceRow.module.css'

/** Đường kẻ trên cùng và các dòng tài nguyên bên dưới. */
export function ResourceList({ children }: { children: ReactNode }) {
  return <div className={styles.list}>{children}</div>
}

/** Một loại tài nguyên: đang dùng bao nhiêu trên tổng, và ai đang dùng ("Dải tài nguyên" trong Figma). */
export function ResourceRow({ resource }: { resource: Resource }) {
  const { name, unit, total, digits, parts } = resource
  const used = parts.reduce((sum, part) => sum + part.value, 0)
  const free = Math.max(total - used, 0)
  // CPU ghi đơn vị ở tổng rồi nên chú giải chỉ có con số.
  const partUnit = unit === 'vCPU' ? '' : ` ${unit}`

  return (
    <section className={styles.row} aria-label={name}>
      <div>
        <h2 className={styles.name}>{name}</h2>
        <p className={styles.amount}>
          <span className={cx(styles.used, isNearLimit(used, total) && styles.high)}>
            {formatNumber(used, digits)}
          </span>
          / {total} {unit}
        </p>
      </div>
      <div className={styles.usage}>
        <div className={styles.bar} aria-hidden>
          {parts.map((part) => (
            <span
              key={part.label}
              className={styles[part.color]}
              style={{ flexGrow: part.value }}
            />
          ))}
          <span style={{ flexGrow: free }} />
        </div>
        <div className={styles.footer}>
          <ul className={styles.legend}>
            {parts.map((part) => (
              <li key={part.label} className={styles.legendItem}>
                <span className={cx(styles.swatch, styles[part.color])} aria-hidden />
                {part.label}
                <span className={styles.legendValue}>
                  {formatNumber(part.value, digits)}
                  {partUnit}
                </span>
              </li>
            ))}
          </ul>
          <p className={styles.free}>
            Còn trống {formatNumber(free, digits)} {unit}
          </p>
        </div>
      </div>
    </section>
  )
}

export function ResourceSkeleton({ name }: { name: string }) {
  return (
    <div className={styles.row}>
      <div className={styles.boneStat}>
        <h2 className={styles.name}>{name}</h2>
        <div className={styles.boneNumber} />
      </div>
      <div className={styles.boneBar} />
    </div>
  )
}
