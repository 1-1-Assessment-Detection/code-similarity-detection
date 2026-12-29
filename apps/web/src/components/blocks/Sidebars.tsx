import type { LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import { Avatar } from '../ui/Avatar'
import { Brand } from '../ui/Brand'
import { Icon, type IconName } from '../ui/Icon'
import { IconButton } from '../ui/IconButton'
import { NavItem } from '../ui/Links'
import styles from './Sidebars.module.css'

type To = LinkProps['to']
type Item<Key extends string> = { key: Key; icon: IconName; label: string }

type DevPage = 'usage' | 'keys' | 'docs'

const devItems: Item<DevPage>[] = [
  { key: 'usage', icon: 'chart-column', label: 'Mức dùng' },
  { key: 'keys', icon: 'key-round', label: 'Khóa API' },
  { key: 'docs', icon: 'book-open', label: 'Tài liệu API' },
]

type DevSidebarProps = {
  active: DevPage
  user: { name: string; email: string }
  links: Record<DevPage | 'home', To>
}

export function DevSidebar({ active, user, links }: DevSidebarProps) {
  return (
    <aside className={cx(styles.sidebar, styles.dev)}>
      <div className={styles.devBrand}>
        <Brand tagline="Dành cho nhà phát triển" />
      </div>
      <nav className={cx(styles.items, styles.grow)} aria-label="Dành cho nhà phát triển">
        {devItems.map(({ key, ...item }) => (
          <NavItem key={key} to={links[key]} active={key === active} {...item} />
        ))}
      </nav>
      <div className={styles.devFooter}>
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

type ResultPage = 'overview' | 'submissions' | 'clusters' | 'graph' | 'pairs'
type ResultLink = 'github' | 'docs' | 'contact'

const resultItems: Item<ResultPage>[] = [
  { key: 'overview', icon: 'chart-column', label: 'Tổng quan' },
  { key: 'submissions', icon: 'file-code', label: 'So theo bài nộp' },
  { key: 'clusters', icon: 'users', label: 'So theo cluster' },
  // Tạm ẩn, bỏ chú thích để hiện lại (cùng với menu trong ReportLayout).
  // { key: 'graph', icon: 'waypoints', label: 'So theo graph' },
  { key: 'pairs', icon: 'list-ordered', label: 'So theo cặp' },
]

const resultLinks: Item<ResultLink>[] = [
  { key: 'github', icon: 'github', label: 'Mã nguồn GitHub' },
  { key: 'docs', icon: 'book-open', label: 'Tài liệu' },
  { key: 'contact', icon: 'mail', label: 'Liên hệ' },
]

type ResultSidebarProps = {
  active?: ResultPage
  links: Record<ResultPage | ResultLink | 'back', To>
  version: string
  collapsed: boolean
  onCollapsedChange: (collapsed: boolean) => void
}

export function ResultSidebar({
  active,
  links,
  version,
  collapsed,
  onCollapsedChange,
}: ResultSidebarProps) {
  return (
    <aside className={cx(styles.sidebar, styles.result, collapsed && styles.collapsed)}>
      <NavItem to={links.back} icon="chevron-left" label="Quay lại phiên" iconOnly={collapsed} />
      <hr className={styles.rule} />
      <nav className={cx(styles.items, styles.grow)} aria-label="Kết quả quét">
        {resultItems.map(({ key, ...item }) => (
          <NavItem key={key} to={links[key]} active={key === active} iconOnly={collapsed} {...item} />
        ))}
      </nav>
      <hr className={styles.rule} />
      <nav className={styles.items} aria-label="Liên kết khác">
        {resultLinks.map(({ key, ...item }) => (
          <NavItem key={key} to={links[key]} iconOnly={collapsed} {...item} />
        ))}
      </nav>
      <hr className={styles.rule} />
      <div className={styles.version}>
        {!collapsed && <Icon name="tag" size={16} />}
        <p>{collapsed ? `v${version}` : `Phiên bản ${version}`}</p>
        <IconButton
          icon="panel-left"
          size="sm"
          tone="muted"
          label={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
          aria-expanded={!collapsed}
          onClick={() => onCollapsedChange(!collapsed)}
        />
      </div>
    </aside>
  )
}
