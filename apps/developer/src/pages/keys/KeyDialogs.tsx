import { useRef, useState } from 'react'
import { Button } from '../../components/ui/Button'
import { Dialog, DialogActions } from '../../components/ui/Dialog'
import { Input } from '../../components/ui/Input'
import { useCopy } from '../../lib/copy'
import { shortId } from '../../lib/format'
import type { ApiKey } from '../../lib/keys'
import { useSubmit } from '../../lib/useSubmit'
import styles from './KeyDialogs.module.css'

// Khớp MaxNameLength trong PortalController.cs.
const maxNameLength = 100

type KeyNameDialogProps = {
  title: string
  note?: string
  submitLabel: string
  defaultName?: string
  /** Báo lỗi bằng ApiError thì hộp thoại vẫn mở và hiện câu báo lỗi. */
  onSubmit: (name: string) => Promise<void>
  onClose: () => void
}

/** Dùng cho cả tạo khóa và đổi tên khóa. */
export function KeyNameDialog({
  title,
  note,
  submitLabel,
  defaultName = '',
  onSubmit,
  onClose,
}: KeyNameDialogProps) {
  const input = useRef<HTMLInputElement>(null)
  const [name, setName] = useState(defaultName)
  const trimmed = name.trim()
  const { pending, error, submit } = useSubmit()

  return (
    <Dialog title={title} size="sm" initialFocus={input} busy={pending} onClose={onClose}>
      <form
        className={styles.form}
        onSubmit={(event) => {
          event.preventDefault()
          if (trimmed && !pending) void submit(() => onSubmit(trimmed))
        }}
      >
        <Input
          ref={input}
          label="Tên khóa"
          note={note}
          error={error}
          maxLength={maxNameLength}
          value={name}
          onChange={(event) => setName(event.target.value)}
          autoComplete="off"
        />
        <DialogActions>
          <Button variant="secondary" disabled={pending} onClick={onClose}>
            Hủy
          </Button>
          <Button type="submit" disabled={!trimmed || pending}>
            {submitLabel}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

export function SecretDialog({ secret, onClose }: { secret: string; onClose: () => void }) {
  const copyButton = useRef<HTMLButtonElement>(null)
  const copy = useCopy()

  return (
    <Dialog
      title="Lưu khóa API của bạn"
      description="Khóa chỉ hiện đầy đủ một lần này. Hãy sao chép và cất ở nơi an toàn, ví dụ biến môi trường trên máy chủ."
      size="lg"
      initialFocus={copyButton}
      persistent
      onClose={onClose}
    >
      <div className={styles.secret}>
        <code className={styles.secretText}>{secret}</code>
        <Button ref={copyButton} variant="secondary" icon="copy" onClick={() => copy(secret)}>
          Sao chép
        </Button>
      </div>
      <DialogActions>
        <Button onClick={onClose}>Tôi đã lưu khóa</Button>
      </DialogActions>
    </Dialog>
  )
}

type RevokeDialogProps = { apiKey: ApiKey; onConfirm: () => Promise<void>; onClose: () => void }

export function RevokeDialog({ apiKey, onConfirm, onClose }: RevokeDialogProps) {
  const cancelButton = useRef<HTMLButtonElement>(null)
  const { pending, error, submit } = useSubmit()

  return (
    <Dialog
      title={`Thu hồi khóa ${apiKey.name}?`}
      // Tên khóa có thể trùng nên phải nêu cả mã theo dõi.
      description={`Khóa có mã theo dõi ${shortId(apiKey.public_id)} sẽ ngừng hoạt động ngay và không khôi phục được. Hệ thống nào còn dùng khóa này sẽ bị từ chối mọi yêu cầu.`}
      size="md"
      initialFocus={cancelButton}
      persistent
      busy={pending}
      onClose={onClose}
    >
      {error && (
        <p role="alert" className={styles.error}>
          {error}
        </p>
      )}
      <DialogActions>
        <Button ref={cancelButton} variant="secondary" disabled={pending} onClick={onClose}>
          Hủy
        </Button>
        <Button variant="danger" disabled={pending} onClick={() => void submit(onConfirm)}>
          Thu hồi khóa
        </Button>
      </DialogActions>
    </Dialog>
  )
}
