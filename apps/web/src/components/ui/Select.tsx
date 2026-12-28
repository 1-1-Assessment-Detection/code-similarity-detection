import { Select as RadixSelect } from 'radix-ui'
import { useId } from 'react'
import { cx } from '../../lib/cx'
import fieldStyles from './Field.module.css'
import filterStyles from './FilterSelect.module.css'
import { Icon } from './Icon'
import menuStyles from './Menu.module.css'

export type SelectOption = { value: string; label: string }

type SelectProps = {
  label: string
  options: SelectOption[]
  value?: string
  defaultValue?: string
  onValueChange?: (value: string) => void
  open?: boolean
  className?: string
}

function OptionList({ options, match }: { options: SelectOption[]; match?: boolean }) {
  return (
    <RadixSelect.Portal>
      <RadixSelect.Content
        position="popper"
        sideOffset={4}
        className={cx(menuStyles.panel, match && menuStyles.match)}
      >
        <RadixSelect.Viewport>
          {options.map((option) => (
            <RadixSelect.Item key={option.value} value={option.value} className={menuStyles.option}>
              <RadixSelect.ItemText>{option.label}</RadixSelect.ItemText>
              <RadixSelect.ItemIndicator>
                <Icon name="check" />
              </RadixSelect.ItemIndicator>
            </RadixSelect.Item>
          ))}
        </RadixSelect.Viewport>
      </RadixSelect.Content>
    </RadixSelect.Portal>
  )
}

export function Select({ label, options, className, ...props }: SelectProps) {
  const id = useId()
  return (
    <div className={cx(fieldStyles.field, className)}>
      <label htmlFor={id} className={fieldStyles.label}>
        {label}
      </label>
      <RadixSelect.Root {...props}>
        <RadixSelect.Trigger id={id} className={fieldStyles.trigger}>
          <RadixSelect.Value />
          <Icon name="chevron-down" />
        </RadixSelect.Trigger>
        <OptionList options={options} match />
      </RadixSelect.Root>
    </div>
  )
}

type FilterSelectProps = SelectProps & { 'data-force'?: 'hover' | 'focus' }

/** Bộ lọc gọn: nhãn và giá trị nằm chung một hàng. */
export function FilterSelect({
  label,
  options,
  className,
  'data-force': force,
  ...props
}: FilterSelectProps) {
  const id = useId()
  return (
    <RadixSelect.Root {...props}>
      <RadixSelect.Trigger
        className={cx(filterStyles.trigger, className)}
        aria-labelledby={`${id}-label ${id}-value`}
        data-force={force}
      >
        <span id={`${id}-label`} className={filterStyles.label}>
          {label}
        </span>
        <span id={`${id}-value`} className={filterStyles.value}>
          <RadixSelect.Value />
        </span>
        <Icon name="chevron-down" size={16} />
      </RadixSelect.Trigger>
      <OptionList options={options} />
    </RadixSelect.Root>
  )
}
