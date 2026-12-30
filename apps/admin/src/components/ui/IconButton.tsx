import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './IconButton.module.css'

type IconButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label'> & {
  icon: IconName
  /** Bắt buộc, vì nút chỉ có hình. */
  label: string
  /** md: ô 36px trong bảng. */
  size?: 'sm' | 'md'
}

export function IconButton({
  icon,
  label,
  size = 'sm',
  className,
  type = 'button',
  ...props
}: IconButtonProps) {
  return (
    <button
      type={type}
      aria-label={label}
      className={cx(styles.button, styles[size], className)}
      {...props}
    >
      <Icon name={icon} size={size === 'md' ? 18 : 16} />
    </button>
  )
}
