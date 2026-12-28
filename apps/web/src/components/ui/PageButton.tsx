import type { ComponentProps } from 'react'
import { Icon } from './Icon'
import styles from './PageButton.module.css'

type PageButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label' | 'type'> & {
  icon: 'chevrons-left' | 'chevron-left' | 'chevron-right' | 'chevrons-right'
  label: string
}

export function PageButton({ icon, label, ...props }: PageButtonProps) {
  return (
    <button type="button" aria-label={label} className={styles.button} {...props}>
      <Icon name={icon} size={16} thin />
    </button>
  )
}
