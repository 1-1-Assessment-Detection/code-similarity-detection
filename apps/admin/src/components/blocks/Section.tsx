import type { ReactNode } from 'react'
import styles from './Section.module.css'

/** Một mục trong trang: tiêu đề và nội dung ngay bên dưới. */
export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className={styles.section}>
      <h2 className={styles.title}>{title}</h2>
      {children}
    </section>
  )
}
