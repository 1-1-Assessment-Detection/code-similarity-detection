import { Link, type LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './Links.module.css'

type NavItemProps = Omit<LinkProps, 'children'> & {
  icon: IconName
  label: string
  active?: boolean
  /** Chỉ hiện icon, dùng khi thanh bên thu gọn. */
  iconOnly?: boolean
}

export function NavItem({ icon, label, active, iconOnly, className, ...props }: NavItemProps) {
  return (
    <Link
      className={cx(styles.nav, active && styles.navActive, className)}
      aria-current={active ? 'page' : undefined}
      aria-label={iconOnly ? label : undefined}
      title={iconOnly ? label : undefined}
      {...props}
    >
      <Icon name={icon} size={20} />
      {!iconOnly && label}
    </Link>
  )
}

export function DevLink({ className, ...props }: Omit<LinkProps, 'children'>) {
  return (
    <Link className={cx(styles.dev, className)} {...props}>
      <Icon name="file-code" />
      Dành cho nhà phát triển
    </Link>
  )
}

export function BackLink({ className, children, ...props }: LinkProps) {
  return (
    <Link className={cx(styles.back, className)} {...props}>
      <Icon name="arrow-left" size={16} />
      {children}
    </Link>
  )
}

type BreadcrumbProps = { to: LinkProps['to']; parent: string; current: string }

export function Breadcrumb({ to, parent, current }: BreadcrumbProps) {
  return (
    <nav aria-label="Đường dẫn">
      <ol className={styles.breadcrumb}>
        <li>
          <Link to={to} className={styles.crumbLink}>
            <Icon name="chevron-left" thin />
            {parent}
          </Link>
        </li>
        <li aria-hidden>/</li>
        <li aria-current="page">{current}</li>
      </ol>
    </nav>
  )
}
