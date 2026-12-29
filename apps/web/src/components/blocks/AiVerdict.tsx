import { Icon } from '../ui/Icon'
import styles from './AiVerdict.module.css'

type AiVerdictProps =
  | { state: 'done'; level: string; children: string }
  | { state: 'loading' | 'error' }

const content = {
  loading: {
    icon: 'loader-circle',
    title: 'AI đang đánh giá cặp này',
    body: 'Kết quả tự hiện khi xong, bạn không cần tải lại trang.',
  },
  error: {
    icon: 'circle-alert',
    title: 'AI chưa đánh giá được cặp này',
    body: 'Điểm giống nhau của thuật toán không bị ảnh hưởng.',
  },
} as const

export function AiVerdict(props: AiVerdictProps) {
  const { icon, title, body } =
    props.state === 'done'
      ? { icon: 'sparkles' as const, title: 'Nhận định của AI', body: props.children }
      : content[props.state]

  return (
    <section className={styles.verdict} aria-label="Nhận định của AI" aria-live="polite">
      <header className={styles.header}>
        <Icon name={icon} />
        <h3 className={styles.title}>{title}</h3>
        {props.state === 'done' && <p>AI đánh giá: {props.level}</p>}
      </header>
      <p className={styles.body}>{body}</p>
    </section>
  )
}
