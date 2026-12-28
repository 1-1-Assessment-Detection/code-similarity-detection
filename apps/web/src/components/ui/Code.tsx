import { cx } from '../../lib/cx'
import styles from './Code.module.css'

type CodeLineProps = { number: number; children: string; matched?: boolean }

export function CodeLine({ number, children, matched }: CodeLineProps) {
  return (
    <div className={cx(styles.line, matched && styles.matched)}>
      <span className={styles.number}>{number}</span>
      <code className={styles.code}>{children}</code>
    </div>
  )
}

type DiffLineProps = { number: number; children: string; kind: 'removed' | 'same' | 'added' }

const signs = { removed: '−', same: ' ', added: '+' } as const

export function DiffLine({ number, children, kind }: DiffLineProps) {
  return (
    <div className={cx(styles.diff, kind !== 'same' && styles[kind])}>
      <span className={styles.number}>{number}</span>
      <span className={styles.sign}>{signs[kind]}</span>
      <code className={styles.diffCode}>{children}</code>
    </div>
  )
}
