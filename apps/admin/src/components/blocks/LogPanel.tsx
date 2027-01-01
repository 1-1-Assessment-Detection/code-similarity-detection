import { useEffect, useRef, type ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { formatClock } from '../../lib/format'
import type { LogLevel } from '../../lib/types'
import styles from './LogPanel.module.css'

export type LogLine = { id: string; at: string; level: LogLevel; label: string; message: string }

type LogPanelProps = {
  label: string
  /** Cũ đứng trước, mới nhất ở dưới cùng. */
  lines: LogLine[]
  selectedId?: string
  /** Bỏ trống thì các dòng không bấm được. */
  onSelect?: (id: string) => void
  /** Cuộn xuống dòng mới nhất mỗi khi danh sách đổi. */
  follow?: boolean
  /** Phần xem đầy đủ một dòng, nằm bên phải. */
  detail?: ReactNode
}

export function LogPanel({ label, lines, selectedId, onSelect, follow, detail }: LogPanelProps) {
  const scroller = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (follow) scroller.current?.scrollTo({ top: scroller.current.scrollHeight })
  }, [follow, lines.length])

  return (
    <div className={styles.panel}>
      <div ref={scroller} className={styles.scroller}>
        {lines.length === 0 ? (
          <p className={styles.empty}>Không có dòng log nào khớp.</p>
        ) : (
          <ol aria-label={label}>
            {lines.map((line) => {
              const content = (
                <>
                  <time className={styles.time}>{formatClock(line.at)}</time>
                  <span className={cx(styles.level, styles[line.level])}>{line.label}</span>
                  <span className={styles.message}>{line.message}</span>
                </>
              )
              return (
                <li key={line.id}>
                  {onSelect ? (
                    <button
                      type="button"
                      className={styles.line}
                      aria-pressed={line.id === selectedId}
                      onClick={() => onSelect(line.id)}
                    >
                      {content}
                    </button>
                  ) : (
                    <div className={styles.line}>{content}</div>
                  )}
                </li>
              )
            })}
          </ol>
        )}
      </div>
      {detail}
    </div>
  )
}
