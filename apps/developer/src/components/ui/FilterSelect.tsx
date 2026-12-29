import { Select } from 'radix-ui'
import { useId } from 'react'
import styles from './FilterSelect.module.css'
import { Icon } from './Icon'
import menuStyles from './Menu.module.css'

type FilterSelectProps = {
  label: string
  options: { value: string; label: string }[]
  value: string
  onValueChange: (value: string) => void
}

/** Bộ lọc gọn: nhãn và giá trị nằm chung một hàng. */
export function FilterSelect({ label, options, ...props }: FilterSelectProps) {
  const id = useId()
  return (
    <Select.Root {...props}>
      <Select.Trigger className={styles.trigger} aria-labelledby={`${id}-label ${id}-value`}>
        <span id={`${id}-label`} className={styles.label}>
          {label}
        </span>
        <span id={`${id}-value`} className={styles.value}>
          <Select.Value />
        </span>
        <Icon name="chevron-down" size={16} />
      </Select.Trigger>
      <Select.Portal>
        <Select.Content position="popper" sideOffset={4} className={menuStyles.panel}>
          <Select.Viewport>
            {options.map((option) => (
              <Select.Item key={option.value} value={option.value} className={menuStyles.option}>
                <Select.ItemText>{option.label}</Select.ItemText>
                <Select.ItemIndicator>
                  <Icon name="check" />
                </Select.ItemIndicator>
              </Select.Item>
            ))}
          </Select.Viewport>
        </Select.Content>
      </Select.Portal>
    </Select.Root>
  )
}
