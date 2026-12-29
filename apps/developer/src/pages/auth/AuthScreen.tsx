import type { ReactNode } from 'react'
import { Brand } from '../../components/ui/Brand'
import { Icon } from '../../components/ui/Icon'
import { links } from '../../lib/links'
import styles from './Auth.module.css'

type AuthScreenProps = {
  title: string
  description: ReactNode
  failure?: string
  children: ReactNode
}

/** Khung các màn trước khi vào được trang: đăng nhập và chưa được cấp quyền. Cùng bố cục với trang quét bài. */
export function AuthScreen({ title, description, failure, children }: AuthScreenProps) {
  return (
    <div className={styles.page}>
      <header>
        <Brand tagline="Dành cho nhà phát triển" />
      </header>
      <main className={styles.main}>
        <div className={styles.heading}>
          <h1 className={styles.title}>{title}</h1>
          <p className={styles.description}>{description}</p>
        </div>
        {failure && (
          <p className={styles.failure} role="alert">
            <Icon name="circle-alert" size={20} />
            {failure}
          </p>
        )}
        {children}
      </main>
      <a href={links.home} className={styles.back}>
        <Icon name="arrow-left" />
        Về trang quét bài
      </a>
    </div>
  )
}
