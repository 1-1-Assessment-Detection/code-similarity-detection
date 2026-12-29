import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './IconButton.module.css'

type IconButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label'> & {
  icon: IconName
  /** Bắt buộc, vì nút chỉ có hình. */
  label: string
  iconSize?: 16 | 20
  outlined?: boolean
}

export function IconButton({
  icon,
  label,
  iconSize = 16,
  outlined = false,
  className,
  type = 'button',
  ...props
}: IconButtonProps) {
  return (
    <button
      type={type}
      aria-label={label}
      className={cx(styles.button, outlined && styles.outlined, className)}
      {...props}
    >
      <Icon name={icon} size={iconSize} />
    </button>
  )
}
