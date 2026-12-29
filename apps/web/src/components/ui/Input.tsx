import { useId, type ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import styles from './Field.module.css'

type InputProps = ComponentProps<'input'> & {
  label: string
  note?: string
  /** Có lỗi thì ô chuyển đỏ và nội dung này thay cho ghi chú. */
  error?: string
  invalid?: boolean
}

export function Input({ label, note, error, invalid, id, className, ...props }: InputProps) {
  const autoId = useId()
  const inputId = id ?? autoId
  const noteId = `${inputId}-note`
  const message = error ?? note
  const isInvalid = invalid ?? Boolean(error)

  return (
    <div className={cx(styles.field, className)}>
      <label htmlFor={inputId} className={styles.label}>
        {label}
      </label>
      <input
        id={inputId}
        className={styles.input}
        aria-invalid={isInvalid || undefined}
        aria-describedby={message ? noteId : undefined}
        {...props}
      />
      {message && (
        <p id={noteId} className={cx(styles.note, isInvalid && styles.noteError)}>
          {message}
        </p>
      )}
    </div>
  )
}
