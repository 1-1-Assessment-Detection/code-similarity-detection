import { links } from '../../lib/links'
import { Avatar } from '../ui/Avatar'
import { Brand } from '../ui/Brand'
import type { IconName } from '../ui/Icon'
import { IconButton } from '../ui/IconButton'
import { NavItem } from '../ui/Links'
import styles from './DevSidebar.module.css'

const items: { to: string; icon: IconName; label: string }[] = [
  { to: links.usage, icon: 'chart-column', label: 'Mức dùng' },
  { to: links.keys, icon: 'key-round', label: 'Khóa API' },
  { to: links.docs, icon: 'book-open', label: 'Tài liệu API' },
]

type DevSidebarProps = {
  path: string
  user: { name: string | null; email: string }
  onLogout: () => void
}

export function DevSidebar({ path, user, onLogout }: DevSidebarProps) {
  const name = user.name || user.email

  return (
    <aside className={styles.sidebar}>
      <div className={styles.brand}>
        <Brand tagline="Dành cho nhà phát triển" />
      </div>
      <nav className={styles.items} aria-label="Dành cho nhà phát triển">
        {items.map((item) => (
          <NavItem key={item.to} active={item.to === path} {...item} />
        ))}
      </nav>
      <div className={styles.footer}>
        <NavItem to={links.home} icon="arrow-left" label="Về trang quét bài" />
        <hr className={styles.rule} />
        <div className={styles.account}>
          <Avatar name={name} />
          <div className={styles.accountText}>
            <p className={styles.accountName}>{name}</p>
            <p className={styles.accountEmail}>{user.email}</p>
          </div>
          <IconButton icon="log-out" label="Đăng xuất" className={styles.logout} onClick={onLogout} />
        </div>
      </div>
    </aside>
  )
}
