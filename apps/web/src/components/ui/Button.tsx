import type { ComponentProps } from 'react'
import { Link, type LinkProps } from 'react-router'
import { cx } from '../../lib/cx'
import styles from './Button.module.css'
import { Icon, type IconName } from './Icon'

type Look = {
  variant?: 'primary' | 'secondary' | 'danger' | 'success' | 'text' | 'text-danger'
  size?: 'md' | 'lg'
  icon?: IconName
}

type ButtonProps = ComponentProps<'button'> & Look
type ButtonLinkProps = LinkProps & Look

export function Button({
  variant = 'primary',
  size = 'md',
  icon,
  className,
  children,
  type = 'button',
  ...props
}: ButtonProps) {
  return (
    <button
      type={type}
      className={cx(styles.button, styles[variant], size === 'lg' && styles.lg, className)}
      {...props}
    >
      {icon && <Icon name={icon} />}
      {children}
    </button>
  )
}

/** Liên kết trông như nút, dùng khi bấm vào là chuyển trang. */
export function ButtonLink({
  variant = 'primary',
  size = 'md',
  icon,
  className,
  children,
  ...props
}: ButtonLinkProps) {
  return (
    <Link
      className={cx(styles.button, styles[variant], size === 'lg' && styles.lg, className)}
      {...props}
    >
      {icon && <Icon name={icon} />}
      {children}
    </Link>
  )
}
