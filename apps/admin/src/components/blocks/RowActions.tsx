import { IconButton } from '../ui/IconButton'
import { TextLink } from '../ui/Links'
import styles from './RowActions.module.css'

type RowActionsProps = {
  name: string
  logsTo: string
  restarting: boolean
  onRestart: () => void
}

/** Hai thao tác cuối dòng của service và container. */
export function RowActions({ name, logsTo, restarting, onRestart }: RowActionsProps) {
  return (
    <div className={styles.actions}>
      <TextLink to={logsTo} aria-label={`Xem log của ${name}`}>
        Xem log
      </TextLink>
      <IconButton
        icon="rotate-ccw"
        size="md"
        label={`Khởi động lại ${name}`}
        disabled={restarting}
        onClick={onRestart}
      />
    </div>
  )
}
