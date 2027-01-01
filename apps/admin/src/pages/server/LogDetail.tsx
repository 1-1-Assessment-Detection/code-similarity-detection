import { formatClock, formatDate } from '../../lib/format'
import { useToast } from '../../lib/toast'
import type { ContainerLog } from '../../lib/types'
import styles from './LogDetail.module.css'
import { levelLabels } from './logLevels'

/** Xem đầy đủ một dòng log. */
export function LogDetail({ log }: { log: ContainerLog }) {
  const showToast = useToast()
  const { at, level, message, source, container, stackTrace } = log
  const info = [
    { label: 'Ngày', value: formatDate(at) },
    { label: 'Nguồn', value: source },
    { label: 'Container', value: container },
  ]

  async function copy() {
    await navigator.clipboard.writeText([message, stackTrace].filter(Boolean).join('\n'))
    showToast('Đã sao chép')
  }

  return (
    <aside className={styles.detail} aria-label="Dòng log đang chọn">
      <header className={styles.header}>
        <h2 className={styles.title}>
          {levelLabels[level]} lúc {formatClock(at)}
        </h2>
        <button type="button" className={styles.copy} onClick={() => void copy()}>
          Sao chép
        </button>
      </header>
      <p className={styles.message}>{message}</p>
      <dl>
        {info.map(({ label, value }) => (
          <div key={label} className={styles.row}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
      {stackTrace && (
        <div className={styles.stack}>
          <h3 className={styles.stackTitle}>Ngăn xếp lỗi</h3>
          <pre className={styles.stackText}>{stackTrace}</pre>
        </div>
      )}
    </aside>
  )
}
