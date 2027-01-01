import { RadioGroup } from 'radix-ui'
import { useId } from 'react'
import styles from './RadioList.module.css'

type RadioListProps<Value extends string> = {
  label: string
  options: { value: Value; label: string; description: string }[]
  value: Value
  onValueChange: (value: Value) => void
}

/** Danh sách chọn một, mỗi lựa chọn có một câu giải thích ("Lựa chọn" trong Figma). */
export function RadioList<Value extends string>({
  label,
  options,
  value,
  onValueChange,
}: RadioListProps<Value>) {
  const id = useId()
  return (
    <RadioGroup.Root
      aria-label={label}
      value={value}
      onValueChange={(next) => onValueChange(next as Value)}
    >
      {options.map((option) => {
        const optionId = `${id}-${option.value}`
        return (
          <div key={option.value} className={styles.option}>
            <RadioGroup.Item
              id={optionId}
              value={option.value}
              className={styles.circle}
              aria-describedby={`${optionId}-text`}
            >
              <RadioGroup.Indicator className={styles.dot} />
            </RadioGroup.Item>
            <div className={styles.text}>
              <label htmlFor={optionId} className={styles.label}>
                {option.label}
              </label>
              <p id={`${optionId}-text`} className={styles.description}>
                {option.description}
              </p>
            </div>
          </div>
        )
      })}
    </RadioGroup.Root>
  )
}
