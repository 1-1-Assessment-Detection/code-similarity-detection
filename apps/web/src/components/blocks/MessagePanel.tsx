import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { Bevel } from '../ui/Bevel'
import { Icon } from '../ui/Icon'
import styles from './MessagePanel.module.css'

type MessagePanelProps = {
  title: string
  children: ReactNode
  tone?: 'default' | 'error'
  action?: ReactNode
}

/** Thay cho cả phần nội dung khi không có gì để xem hoặc không tải được. */
export function MessagePanel({ title, children, tone = 'default', action }: MessagePanelProps) {
  const isError = tone === 'error'
  return (
    <Bevel
      tone={tone}
      className={cx(styles.panel, isError && styles.error)}
      role={isError ? 'alert' : undefined}
    >
      <h2 className={styles.title}>
        {isError && <Icon name="circle-alert" size={24} />}
        {title}
      </h2>
      <p className={styles.text}>{children}</p>
      {action}
    </Bevel>
  )
}
