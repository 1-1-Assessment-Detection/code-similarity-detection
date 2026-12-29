import { Bevel } from '../../components/ui/Bevel'
import { Icon } from '../../components/ui/Icon'
import { useCopy } from '../../lib/copy'
import styles from './CodeBlock.module.css'

export function CodeBlock({ title, code }: { title: string; code: string }) {
  const copy = useCopy()

  return (
    <Bevel tone="code">
      <div className={styles.header}>
        <p>{title}</p>
        <button
          type="button"
          className={styles.copy}
          aria-label={`Sao chép: ${title}`}
          onClick={() => copy(code)}
        >
          <Icon name="copy" size={16} />
        </button>
      </div>
      <pre className={styles.body}>
        <code>{code}</code>
      </pre>
    </Bevel>
  )
}
