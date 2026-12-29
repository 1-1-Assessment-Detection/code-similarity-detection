import styles from './Avatar.module.css'

/** Chữ cái đầu của tên gọi (từ cuối cùng trong họ tên tiếng Việt). */
export function Avatar({ name }: { name: string }) {
  const initial = name.trim().split(/\s+/).at(-1)?.charAt(0).toUpperCase()
  return (
    <span className={styles.avatar} aria-hidden>
      {initial}
    </span>
  )
}
