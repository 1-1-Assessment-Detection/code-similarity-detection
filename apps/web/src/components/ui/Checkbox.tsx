import { Checkbox as RadixCheckbox } from 'radix-ui'
import { useId, type ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './Checkbox.module.css'
import { Icon } from './Icon'

type CheckboxProps = {
  children: ReactNode
  checked?: boolean
  defaultChecked?: boolean
  onCheckedChange?: (checked: boolean) => void
  className?: string
  'data-force'?: 'focus'
}

export function Checkbox({ children, onCheckedChange, className, ...props }: CheckboxProps) {
  const id = useId()
  return (
    <div className={cx(styles.row, className)}>
      <RadixCheckbox.Root
        id={id}
        className={styles.box}
        onCheckedChange={(checked) => onCheckedChange?.(checked === true)}
        {...props}
      >
        <RadixCheckbox.Indicator>
          <Icon name="check" size={14} />
        </RadixCheckbox.Indicator>
      </RadixCheckbox.Root>
      <label htmlFor={id}>{children}</label>
    </div>
  )
}
