import type { ReactNode } from 'react'
import { Link, type LinkProps } from 'react-router'
import { Icon, type IconName } from './Icon'
import styles from './Info.module.css'

export function InfoItem({ icon, children }: { icon: IconName; children: ReactNode }) {
  return (
    <p className={styles.info}>
      <Icon name={icon} />
      {children}
    </p>
  )
}

type StatCardProps = {
  icon: IconName
  label: string
  value: ReactNode
  hint?: string
  link?: { to: LinkProps['to']; label: string }
}

export function StatCard({ icon, label, value, hint, link }: StatCardProps) {
  return (
    <div className={styles.card}>
      <span className={styles.cardIcon}>
        <Icon name={icon} size={28} />
      </span>
      <div className={styles.cardBody}>
        <p className={styles.cardLabel}>{label}</p>
        <p className={styles.cardValue}>{value}</p>
        {hint && <p className={styles.cardHint}>{hint}</p>}
        {link && (
          <Link to={link.to} className={styles.cardLink}>
            {link.label}
          </Link>
        )}
      </div>
    </div>
  )
}
