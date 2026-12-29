import { Select as RadixSelect } from 'radix-ui'
import { cx } from '../../lib/cx'
import { Icon } from './Icon'
import menuStyles from './Menu.module.css'
import styles from './PageSizeSelect.module.css'

export type PageSize = number | 'all'

const options: PageSize[] = [10, 20, 50, 100, 'all']

type PageSizeSelectProps = {
  value: PageSize
  onValueChange: (value: PageSize) => void
  open?: boolean
}

/** Danh sách mở lên trên vì ô này nằm ở chân khung. */
export function PageSizeSelect({ value, onValueChange, open }: PageSizeSelectProps) {
  return (
    <RadixSelect.Root
      value={String(value)}
      onValueChange={(next) => onValueChange(next === 'all' ? 'all' : Number(next))}
      open={open}
    >
      <RadixSelect.Trigger className={styles.trigger} aria-label="Số mục mỗi trang">
        <RadixSelect.Value />
        <Icon name="chevron-down" size={16} thin />
      </RadixSelect.Trigger>
      <RadixSelect.Portal>
        <RadixSelect.Content
          position="popper"
          side="top"
          align="start"
          sideOffset={4}
          className={cx(menuStyles.panel, styles.panel)}
        >
          <RadixSelect.Viewport>
            {options.map((option) => (
              <RadixSelect.Item
                key={option}
                value={String(option)}
                className={cx(menuStyles.option, styles.option)}
              >
                <RadixSelect.ItemText>{option === 'all' ? 'Tất cả' : option}</RadixSelect.ItemText>
              </RadixSelect.Item>
            ))}
          </RadixSelect.Viewport>
        </RadixSelect.Content>
      </RadixSelect.Portal>
    </RadixSelect.Root>
  )
}
