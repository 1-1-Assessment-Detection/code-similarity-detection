import { cx } from '../../lib/cx'
import { roleLabels, type Role } from '../../lib/types'
import styles from './RoleBadge.module.css'

export function RoleBadge({ role }: { role: Role }) {
  return <span className={cx(styles.badge, styles[role])}>{roleLabels[role]}</span>
}
