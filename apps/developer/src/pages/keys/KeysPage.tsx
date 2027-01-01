import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { ErrorPanel } from '../../components/blocks/ErrorPanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Bevel } from '../../components/ui/Bevel'
import { Button, ButtonLink } from '../../components/ui/Button'
import { TextLink } from '../../components/ui/Links'
import { keysApi, type ApiKey } from '../../lib/keys'
import { links } from '../../lib/links'
import { tellOtherWindows, useOtherWindows, useWindowReturn } from '../../lib/windows'
import { KeyNameDialog, RevokeDialog, SecretDialog } from './KeyDialogs'
import styles from './KeysPage.module.css'
import { KeysSkeleton, KeysTable } from './KeysTable'

// Một biến duy nhất nên không bao giờ có hai hộp thoại chồng lên nhau.
type OpenDialog =
  | { type: 'create' }
  | { type: 'secret'; secret: string }
  | { type: 'rename'; apiKey: ApiKey }
  | { type: 'revoke'; apiKey: ApiKey }

export function KeysPage() {
  const [keys, setKeys] = useState<ApiKey[]>()
  const [failed, setFailed] = useState(false)
  const [dialog, setDialog] = useState<OpenDialog>()
  const close = () => setDialog(undefined)

  // Tải lại mà lỗi thì vẫn giữ danh sách đang có. Nhiều lần tải chồng nhau thì chỉ lấy lần cuối.
  const lastLoad = useRef(0)
  const load = useCallback(() => {
    const turn = ++lastLoad.current
    return keysApi.list().then(
      (list) => {
        if (turn !== lastLoad.current) return
        setKeys(list)
        setFailed(false)
      },
      () => {
        if (turn === lastLoad.current) setFailed(true)
      },
    )
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  // Khóa có thể vừa được tạo, đổi tên hoặc thu hồi ở nơi khác.
  useOtherWindows('keys', () => void load())
  useWindowReturn(() => void load())

  // Lỗi cũng tải lại danh sách: có thể máy chủ đã làm xong nhưng phản hồi bị mất giữa đường.
  async function create(name: string) {
    try {
      const { secret } = await keysApi.create(name)
      setDialog({ type: 'secret', secret })
    } finally {
      tellOtherWindows('keys')
      void load()
    }
  }

  async function change(action: Promise<unknown>) {
    try {
      await action
    } finally {
      tellOtherWindows('keys')
      await load()
    }
    close()
  }

  const createButton = (
    <Button icon="plus" onClick={() => setDialog({ type: 'create' })}>
      Tạo khóa API mới
    </Button>
  )

  function renderList() {
    if (!keys && failed) {
      return (
        <ErrorPanel
          title="Chưa tải được danh sách khóa"
          onRetry={() => {
            setFailed(false)
            void load()
          }}
        >
          Các khóa đang dùng vẫn hoạt động. Kiểm tra kết nối mạng rồi thử lại.
        </ErrorPanel>
      )
    }
    if (!keys) return <KeysSkeleton />
    if (keys.length === 0) return <NoKeys action={createButton} />
    return (
      <>
        <KeysTable
          keys={keys}
          onRename={(apiKey) => setDialog({ type: 'rename', apiKey })}
          onRevoke={(apiKey) => setDialog({ type: 'revoke', apiKey })}
        />
        <p className={styles.note}>
          Muốn biết khóa nào đang gửi nhiều yêu cầu?
          <TextLink to={links.usage}>Xem mức dùng</TextLink>
        </p>
      </>
    )
  }

  return (
    <div className={styles.page}>
      <PageHeader
        title="Khóa API"
        description="Gửi khóa trong header X-API-Key để xác thực. Không chia sẻ khóa hoặc đặt khóa trong mã chạy ở trình duyệt."
        action={keys?.length !== 0 && createButton}
      />

      {renderList()}

      {dialog?.type === 'create' && (
        <KeyNameDialog
          title="Tạo khóa API mới"
          note="Đặt theo hệ thống sẽ dùng khóa để dễ nhận biết."
          submitLabel="Tạo khóa"
          onSubmit={create}
          onClose={close}
        />
      )}
      {dialog?.type === 'secret' && <SecretDialog secret={dialog.secret} onClose={close} />}
      {dialog?.type === 'rename' && (
        <KeyNameDialog
          title="Đổi tên khóa API"
          submitLabel="Lưu tên mới"
          defaultName={dialog.apiKey.name}
          onSubmit={(name) => change(keysApi.rename(dialog.apiKey.id, name))}
          onClose={close}
        />
      )}
      {dialog?.type === 'revoke' && (
        <RevokeDialog
          name={dialog.apiKey.name}
          onConfirm={() => change(keysApi.revoke(dialog.apiKey.id))}
          onClose={close}
        />
      )}
    </div>
  )
}

function NoKeys({ action }: { action: ReactNode }) {
  return (
    <Bevel className={styles.empty}>
      <div className={styles.emptyText}>
        <h2 className={styles.emptyTitle}>Chưa có khóa nào</h2>
        <p>
          Tạo khóa đầu tiên để hệ thống khác gửi bài nộp sang quét. Mỗi hệ thống nên dùng một khóa
          riêng để dễ theo dõi và thu hồi.
        </p>
      </div>
      <div className={styles.emptyActions}>
        {action}
        <ButtonLink to={links.docs} variant="secondary" icon="book-open">
          Xem tài liệu API
        </ButtonLink>
      </div>
    </Bevel>
  )
}
