import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './EmptyState.module.css'
import { Icon, type IconName } from './Icon'

type EmptyStateProps = {
  icon: IconName
  title: string
  description: string
  tone?: 'neutral' | 'error'
  action?: ReactNode
}

export function EmptyState({ icon, title, description, tone = 'neutral', action }: EmptyStateProps) {
  return (
    <div className={styles.empty} role={tone === 'error' ? 'alert' : undefined}>
      <span className={cx(styles.icon, tone === 'error' && styles.iconError)}>
        <Icon name={icon} size={32} />
      </span>
      <p className={styles.title}>{title}</p>
      <p className={styles.description}>{description}</p>
      {action}
    </div>
  )
}
