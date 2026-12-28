import { useId, useState, type Ref } from 'react'
import { cx } from '../../lib/cx'
import styles from './CodeInput.module.css'
import field from './Field.module.css'

const LENGTH = 6
const onlyDigits = (text: string) => text.replace(/\D/g, '').slice(0, LENGTH)

type CodeInputProps = {
  label: string
  value: string
  onChange: (value: string) => void
  error?: string
  ref?: Ref<HTMLInputElement>
}

/**
 * Ô nhập mã 6 số. Thật ra là một ô nhập duy nhất nằm trong suốt trên 6 khung,
 * nên dán, xóa lùi và tự điền mã từ tin nhắn đều chạy như ô thường.
 */
export function CodeInput({ label, value, onChange, error, ref }: CodeInputProps) {
  const id = useId()
  const [focused, setFocused] = useState(false)
  const current = Math.min(value.length, LENGTH - 1)

  return (
    <div className={field.field}>
      <label htmlFor={id} className={field.label}>
        {label}
      </label>
      <div className={styles.code}>
        {Array.from({ length: LENGTH }, (_, index) => (
          <span
            key={index}
            aria-hidden
            className={cx(
              styles.cell,
              error && styles.invalid,
              focused && index === current && styles.current,
            )}
          >
            {value[index]}
          </span>
        ))}
        <input
          ref={ref}
          id={id}
          className={styles.input}
          value={value}
          inputMode="numeric"
          autoComplete="one-time-code"
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `${id}-note` : undefined}
          onChange={(event) => onChange(onlyDigits(event.target.value))}
          onPaste={(event) => {
            // Dán là thay cả mã, kể cả khi đang có số cũ.
            event.preventDefault()
            onChange(onlyDigits(event.clipboardData.getData('text')))
          }}
          onSelect={(event) => {
            // Con trỏ luôn ở cuối để khớp với khung đang sáng.
            const input = event.currentTarget
            const end = input.value.length
            if (input.selectionStart !== end) input.setSelectionRange(end, end)
          }}
          onFocus={() => setFocused(true)}
          onBlur={() => setFocused(false)}
        />
      </div>
      {error && (
        <p id={`${id}-note`} role="alert" className={cx(field.note, field.noteError)}>
          {error}
        </p>
      )}
    </div>
  )
}
