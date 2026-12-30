import type { ReactNode } from 'react'
import { Breadcrumb } from '../ui/Links'
import { StatusLabel, type Status } from '../ui/StatusLabel'
import styles from './DetailHeader.module.css'

type DetailHeaderProps = {
  parent: { to: string; label: string }
  /** Tên trong đường dẫn. */
  name: string
  title?: string
  status: Status
  description: string
  actions: ReactNode
}

/** Đầu trang chi tiết: đường dẫn, tên, trạng thái và các nút. */
export function DetailHeader({
  parent,
  name,
  title = name,
  status,
  description,
  actions,
}: DetailHeaderProps) {
  return (
    <header className={styles.header}>
      <Breadcrumb to={parent.to} parent={parent.label} current={name} />
      <div className={styles.row}>
        <div className={styles.main}>
          <div className={styles.titleRow}>
            <h1 className={styles.title}>{title}</h1>
            <StatusLabel status={status} />
          </div>
          <p className={styles.description}>{description}</p>
        </div>
        <div className={styles.actions}>{actions}</div>
      </div>
    </header>
  )
}
