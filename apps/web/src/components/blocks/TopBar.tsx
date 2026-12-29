import type { ReactNode } from 'react'
import { Link, type LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import { Avatar } from '../ui/Avatar'
import { Brand } from '../ui/Brand'
import { ButtonLink } from '../ui/Button'
import { IconButton } from '../ui/IconButton'
import { DevLink, NavItem } from '../ui/Links'
import styles from './TopBar.module.css'

type To = LinkProps['to']

type TopBarProps = {
  /** Bỏ trống khi chưa đăng nhập. */
  user?: { name: string }
  active?: 'scans' | 'account'
  links: { scans: To; developers: To; account: To; login: To }
  /** Nút riêng của trang, ví dụ tải và chia sẻ báo cáo. Ẩn khi khung hẹp. */
  actions?: ReactNode
  onMenuOpen: () => void
}

export function TopBar({ user, active, links, actions, onMenuOpen }: TopBarProps) {
  return (
    <header className={styles.container}>
      <div className={styles.bar}>
        <div className={styles.left}>
          <Brand />
          <nav className={styles.wide} aria-label="Chính">
            <NavItem
              to={links.scans}
              icon="folder-search"
              label="Lượt quét"
              active={active === 'scans'}
            />
          </nav>
        </div>
        <div className={styles.right}>
          {actions && (
            <div className={cx(styles.wide, styles.divided)}>
              <div className={styles.actions}>{actions}</div>
            </div>
          )}
          <div className={cx(styles.wide, styles.divided)}>
            <DevLink to={links.developers} />
          </div>
          {user ? (
            <Link
              to={links.account}
              className={cx(styles.account, active === 'account' && styles.accountActive)}
              aria-current={active === 'account' ? 'page' : undefined}
              aria-label={`Tài khoản: ${user.name}`}
            >
              <Avatar name={user.name} />
              <span className={styles.accountName}>{user.name}</span>
            </Link>
          ) : (
            <ButtonLink to={links.login} variant="secondary">
              Đăng nhập
            </ButtonLink>
          )}
          <IconButton
            icon="menu"
            label="Mở menu"
            tone="strong"
            size="lg"
            iconSize={24}
            className={styles.menu}
            onClick={onMenuOpen}
          />
        </div>
      </div>
    </header>
  )
}
