import { cx } from '../../lib/cx'
import styles from './ReportSkeleton.module.css'

function Lines({ count }: { count: number }) {
  return Array.from({ length: count }, (_, index) => <span key={index} className={styles.line} />)
}

/** Khung xám của trang Tổng quan khi đang tải. */
export function ReportSkeleton() {
  return (
    <div role="status" className={styles.skeleton}>
      <span className="visually-hidden">Đang tải kết quả quét</span>
      <div className={styles.top} aria-hidden>
        <div className={styles.card}>
          <span className={styles.heading} />
          <Lines count={5} />
          <span className={styles.block} />
        </div>
        <div className={styles.stack}>
          {[1, 2, 3].map((key) => (
            <div key={key} className={cx(styles.card, styles.stat)}>
              <span className={styles.line} />
              <span className={styles.number} />
              <span className={styles.line} />
            </div>
          ))}
        </div>
        <div className={styles.card}>
          <span className={styles.heading} />
          <span className={styles.chart} />
          <Lines count={2} />
        </div>
      </div>
      <div className={styles.bottom} aria-hidden>
        {[1, 2].map((key) => (
          <div key={key} className={styles.card}>
            <span className={styles.heading} />
            <Lines count={1} />
            {Array.from({ length: 5 }, (_, index) => (
              <span key={index} className={styles.row} />
            ))}
          </div>
        ))}
      </div>
    </div>
  )
}
