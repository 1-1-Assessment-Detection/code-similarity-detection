import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import { Icon } from './Icon'
import styles from './SearchInput.module.css'

type SearchInputProps = Omit<ComponentProps<'input'>, 'type' | 'aria-label'> & { label: string }

/** Ô tìm kiếm không có nhãn nhìn thấy, nên `label` được đọc cho trình đọc màn hình. */
export function SearchInput({ label, placeholder = label, className, ...props }: SearchInputProps) {
  return (
    <div className={cx(styles.box, className)}>
      <Icon name="search" />
      <input type="search" aria-label={label} placeholder={placeholder} {...props} />
    </div>
  )
}
