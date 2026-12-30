import { Link, type LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './Links.module.css'

type NavItemProps = Omit<LinkProps, 'children' | 'className'> & {
  icon: IconName
  label: string
  active?: boolean
}

export function NavItem({ icon, label, active, ...props }: NavItemProps) {
  return (
    <Link
      className={cx(styles.nav, active && styles.navActive)}
      aria-current={active ? 'page' : undefined}
      {...props}
    >
      <Icon name={icon} size={20} />
      {label}
    </Link>
  )
}

/** Liên kết chữ xanh, dùng trong bảng và trong câu. */
export function TextLink({ plain, ...props }: Omit<LinkProps, 'className'> & {
  /** Giữ màu chữ xung quanh, chỉ gạch chân khi rê chuột. */
  plain?: boolean
}) {
  return <Link className={cx(styles.text, plain && styles.plain)} {...props} />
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
