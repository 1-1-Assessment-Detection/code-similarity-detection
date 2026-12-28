import { Switch as RadixSwitch } from 'radix-ui'
import { useId } from 'react'
import styles from './Switch.module.css'

type SwitchProps = {
  label: string
  checked: boolean
  onCheckedChange: (checked: boolean) => void
}

/** `label` chỉ đọc cho trình đọc màn hình, cạnh nút ghi trạng thái bật hay tắt. */
export function Switch({ label, checked, onCheckedChange }: SwitchProps) {
  const id = useId()
  return (
    <div className={styles.row}>
      <RadixSwitch.Root
        id={id}
        aria-label={label}
        checked={checked}
        onCheckedChange={onCheckedChange}
        className={styles.switch}
      >
        <RadixSwitch.Thumb className={styles.thumb} />
      </RadixSwitch.Root>
      <label htmlFor={id}>{checked ? 'Đang bật' : 'Đang tắt'}</label>
    </div>
  )
}
