import { useId, type ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import styles from './Input.module.css'

type InputProps = ComponentProps<'input'> & {
  label: string
  note?: string
  /** Có lỗi thì ô chuyển đỏ và nội dung này thay cho ghi chú. */
  error?: string
}

export function Input({ label, note, error, id, ...props }: InputProps) {
  const autoId = useId()
  const inputId = id ?? autoId
  const noteId = `${inputId}-note`
  const message = error ?? note

  return (
    <div className={styles.field}>
      <label htmlFor={inputId} className={styles.label}>
        {label}
      </label>
      <input
        id={inputId}
        className={styles.input}
        aria-invalid={error ? true : undefined}
        aria-describedby={message ? noteId : undefined}
        {...props}
      />
      {message && (
        <p
          id={noteId}
          role={error ? 'alert' : undefined}
          className={cx(styles.note, error && styles.noteError)}
        >
          {message}
        </p>
      )}
    </div>
  )
}
