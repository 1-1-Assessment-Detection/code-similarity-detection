import type { ReactNode } from 'react'
import { Bevel } from '../ui/Bevel'
import { Button } from '../ui/Button'
import { Icon } from '../ui/Icon'
import styles from './ErrorPanel.module.css'

type ErrorPanelProps = { title: string; children: ReactNode; onRetry: () => void }

/** Thay cho phần nội dung khi không tải được. */
export function ErrorPanel({ title, children, onRetry }: ErrorPanelProps) {
  return (
    <Bevel tone="error" className={styles.panel} role="alert">
      <h2 className={styles.title}>
        <Icon name="circle-alert" size={24} />
        {title}
      </h2>
      <p className={styles.text}>{children}</p>
      <Button onClick={onRetry}>Thử lại</Button>
    </Bevel>
  )
}
