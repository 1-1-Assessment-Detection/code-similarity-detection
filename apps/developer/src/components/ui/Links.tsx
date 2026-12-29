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

/** Liên kết chữ xanh đặt trong câu. */
export function TextLink(props: Omit<LinkProps, 'className'>) {
  return <Link className={styles.text} {...props} />
}
