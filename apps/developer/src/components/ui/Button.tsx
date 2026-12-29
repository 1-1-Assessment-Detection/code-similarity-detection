import type { ComponentProps } from 'react'
import { Link, type LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import styles from './Button.module.css'
import { Icon, type IconName } from './Icon'

type Look = {
  variant?: 'primary' | 'secondary' | 'danger' | 'text'
  icon?: IconName
}

type ButtonProps = ComponentProps<'button'> & Look
type ButtonLinkProps = LinkProps & Look

export function Button({
  variant = 'primary',
  icon,
  className,
  children,
  type = 'button',
  ...props
}: ButtonProps) {
  return (
    <button type={type} className={cx(styles.button, styles[variant], className)} {...props}>
      {icon && <Icon name={icon} />}
      {children}
    </button>
  )
}

/** Liên kết trông như nút, dùng khi bấm vào là chuyển trang. */
export function ButtonLink({
  variant = 'primary',
  icon,
  className,
  children,
  ...props
}: ButtonLinkProps) {
  return (
    <Link className={cx(styles.button, styles[variant], className)} {...props}>
      {icon && <Icon name={icon} />}
      {children}
    </Link>
  )
}
