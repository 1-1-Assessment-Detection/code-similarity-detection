import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import { Icon, type IconName } from './Icon'
import styles from './IconButton.module.css'

type IconButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label'> & {
  icon: IconName
  /** Bắt buộc, vì nút chỉ có hình. */
  label: string
  tone?: 'primary' | 'danger' | 'neutral' | 'strong' | 'muted'
  size?: 'sm' | 'md' | 'lg'
  iconSize?: 16 | 18 | 20 | 24
  thin?: boolean
  outlined?: boolean
}

export function IconButton({
  icon,
  label,
  tone = 'neutral',
  size = 'md',
  iconSize = 18,
  thin,
  outlined = false,
  className,
  type = 'button',
  ...props
}: IconButtonProps) {
  return (
    <button
      type={type}
      aria-label={label}
      className={cx(
        styles.button,
        styles[tone],
        styles[size],
        outlined && styles.outlined,
        className,
      )}
      {...props}
    >
      <Icon name={icon} size={iconSize} thin={thin} />
    </button>
  )
}
