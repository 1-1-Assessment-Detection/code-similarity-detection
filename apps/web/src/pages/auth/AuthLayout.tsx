import { useEffect, useRef, type ReactNode } from 'react'
import { Banner } from '../../components/ui/Banner'
import { Brand } from '../../components/ui/Brand'
import { BackLink } from '../../components/ui/Links'
import { cx } from '../../lib/cx'
import styles from './Auth.module.css'

type AuthLayoutProps = {
  title: string
  description: string
  /** Lỗi không thuộc riêng ô nào, ví dụ sai mật khẩu hoặc mất mạng. */
  failure?: string
  /** Các ô sát nhau hơn, dùng cho form dài. */
  compact?: boolean
  children: ReactNode
  /** Dòng liên kết phía dưới form. */
  footer?: ReactNode
}

export function AuthLayout({ title, description, failure, compact, children, footer }: AuthLayoutProps) {
  const heading = useRef<HTMLHeadingElement>(null)

  // Chuyển màn thì trình đọc màn hình đọc tiêu đề mới. Màn nào có ô cần nhập ngay sẽ tự lấy lại.
  useEffect(() => {
    document.title = `${title} · CSD`
    if (document.activeElement === document.body) heading.current?.focus()
  }, [title])

  return (
    <div className={styles.page}>
      <header>
        <Brand />
      </header>
      <main className={styles.main}>
        <div className={styles.heading}>
          <h1 ref={heading} tabIndex={-1} className={styles.title}>
            {title}
          </h1>
          <p className={styles.description}>{description}</p>
        </div>
        <div className={cx(styles.content, compact && styles.compact)}>
          {failure && <Banner tone="error">{failure}</Banner>}
          {children}
        </div>
        {footer && <p className={styles.footer}>{footer}</p>}
      </main>
      <BackLink to="/" className={styles.back}>
        Quét không cần tài khoản
      </BackLink>
    </div>
  )
}
