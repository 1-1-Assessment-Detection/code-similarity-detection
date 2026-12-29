import { useState, type ReactNode } from 'react'
import { TopBar } from '../components/blocks/TopBar'
import { Dialog } from '../components/ui/Dialog'
import { NavItem } from '../components/ui/Links'
import { cx } from '../lib/cx'
import { useSession } from '../lib/session'
import styles from './AppShell.module.css'

// Trang nhà phát triển là ứng dụng riêng (apps/developer), nên cần địa chỉ đầy đủ, có http:// hoặc https://.
const developerUrl: string = import.meta.env.DEVELOPER_URL || 'http://localhost:5174'

const links = { scans: '/', developers: developerUrl, account: '/account', login: '/login' }

type AppShellProps = {
  active?: 'scans' | 'account'
  actions?: ReactNode
  /** Khoảng cách rộng hơn, dùng cho trang chủ. */
  spacious?: boolean
  /** Lề hai bên hẹp hơn, dùng cho trang cần đặt hai bài cạnh nhau. */
  compact?: boolean
  /** Có thanh bên thì trang chia cột, thanh trên và thanh bên đứng yên khi cuộn. */
  sidebar?: ReactNode
  /** Khung nằm cạnh phải nội dung, chỉ dùng cùng thanh bên. */
  panel?: ReactNode
  /** Mục thêm trong menu di động, thay cho thanh bên. */
  menu?: ReactNode
  children: ReactNode
}

/** Khung chung của trang người dùng: thanh trên, menu di động và phần nội dung. */
export function AppShell({
  active,
  actions,
  spacious,
  compact,
  sidebar,
  panel,
  menu,
  children,
}: AppShellProps) {
  const { user } = useSession()
  const [menuOpen, setMenuOpen] = useState(false)

  return (
    <>
      <div className={sidebar ? styles.stickyBar : undefined}>
        <TopBar
          user={user ? { name: user.name ?? user.email } : undefined}
          active={active}
          links={links}
          actions={actions}
          onMenuOpen={() => setMenuOpen(true)}
        />
      </div>
      {sidebar ? (
        <div className={styles.columns}>
          <div className={styles.sidebar}>
            <div>{sidebar}</div>
          </div>
          <main className={styles.report}>{children}</main>
          {panel}
        </div>
      ) : (
        <main className={cx(styles.content, spacious && styles.spacious, compact && styles.compact)}>{children}</main>
      )}
      <Dialog open={menuOpen} onOpenChange={setMenuOpen} title="Menu" footer={null} plainFooter>
        {/* Bấm vào liên kết nào cũng đóng menu. Phím Enter trên liên kết cũng tạo ra click. */}
        {/* eslint-disable-next-line jsx-a11y/click-events-have-key-events, jsx-a11y/no-noninteractive-element-interactions */}
        <nav aria-label="Menu" className={styles.menu} onClick={() => setMenuOpen(false)}>
          {menu}
          <NavItem to={links.scans} icon="folder-search" label="Lượt quét" active={active === 'scans' && !menu} />
          <NavItem to={links.developers} icon="file-code" label="Dành cho nhà phát triển" />
        </nav>
      </Dialog>
    </>
  )
}
