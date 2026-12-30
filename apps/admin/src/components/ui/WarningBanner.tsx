import type { ReactNode } from 'react'
import { Icon } from './Icon'
import styles from './WarningBanner.module.css'

export function WarningBanner({ children, action }: { children: ReactNode; action?: ReactNode }) {
  return (
    <div className={styles.banner} role="alert">
      <Icon name="triangle-alert" size={20} />
      <p className={styles.text}>{children}</p>
      {action}
    </div>
  )
}
