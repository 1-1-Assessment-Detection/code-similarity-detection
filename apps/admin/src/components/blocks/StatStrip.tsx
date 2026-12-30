import styles from './StatStrip.module.css'

type StatStripProps = { stats: { label: string; value: string; unit?: string }[] }

/** Hàng chỉ số ngăn nhau bằng vạch dọc. */
export function StatStrip({ stats }: StatStripProps) {
  return (
    <dl className={styles.strip}>
      {stats.map(({ label, value, unit }) => (
        <div key={label} className={styles.stat}>
          <dt>{label}</dt>
          <dd className={styles.value}>
            <span className={styles.number}>{value}</span>
            {unit}
          </dd>
        </div>
      ))}
    </dl>
  )
}
