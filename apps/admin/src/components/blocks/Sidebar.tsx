import { links } from '../../lib/links'
import { Avatar } from '../ui/Avatar'
import { Brand } from '../ui/Brand'
import type { IconName } from '../ui/Icon'
import { NavItem } from '../ui/Links'
import styles from './Sidebar.module.css'

const items: { to: string; icon: IconName; label: string }[] = [
  { to: links.accounts, icon: 'users', label: 'Tài khoản' },
  { to: links.services, icon: 'cloud', label: 'Service' },
  { to: links.server, icon: 'server', label: 'Máy chủ' },
]

type SidebarProps = { path: string; user: { name: string; email: string } }

export function Sidebar({ path, user }: SidebarProps) {
  return (
    <aside className={styles.sidebar}>
      <div className={styles.brand}>
        <Brand tagline="Quản trị hệ thống" />
      </div>
      <nav className={styles.items} aria-label="Quản trị hệ thống">
        {items.map((item) => (
          <NavItem
            key={item.to}
            active={path === item.to || path.startsWith(`${item.to}/`)}
            {...item}
          />
        ))}
      </nav>
      <div className={styles.footer}>
        <NavItem to={links.home} icon="arrow-left" label="Về trang quét bài" />
        <hr className={styles.rule} />
        <div className={styles.account}>
          <Avatar name={user.name} />
          <div className={styles.accountText}>
            <p className={styles.accountName}>{user.name}</p>
            <p className={styles.accountEmail}>{user.email}</p>
          </div>
        </div>
      </div>
    </aside>
  )
}
