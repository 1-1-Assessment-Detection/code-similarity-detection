import { useEffect, useState, type SubmitEvent } from 'react'
import copy from '../../assets/developer/copy-light.svg'
import pencil from '../../assets/developer/pencil.svg'
import trash from '../../assets/developer/trash.svg'
import { createKey, listKeys, listProjects, renameKey, revokeKey, type ApiKey } from './portalApi'
import { formatDate, shortId } from './usageView'
import { CopyButton, Dialog, PageHead } from './ui'

// Khóa tạo ở đây thuộc dự án này; giao diện chưa có chỗ chọn dự án
const projectName = 'Nhóm 1.2'

type Modal =
  | { type: 'create' }
  | { type: 'created'; key: string }
  | { type: 'rename'; target: ApiKey }
  | { type: 'revoke'; target: ApiKey }

type Props = {
  onDocs: () => void
  onUsage: () => void
}

export default function KeysPage({ onDocs, onUsage }: Props) {
  const [keys, setKeys] = useState<ApiKey[] | null>(null)
  const [error, setError] = useState('')
  const [modal, setModal] = useState<Modal | null>(null)
  const [busy, setBusy] = useState(false)
  const close = () => { setModal(null); setError('') }

  const load = () => listKeys().then((ks) => { setKeys(ks); setError('') }, (e: Error) => setError(e.message))
  useEffect(() => { load() }, [])

  // Gọi máy chủ; lỗi thì hiện thông báo và giữ hộp thoại để thử lại
  const run = async (action: () => Promise<Modal | null>) => {
    setBusy(true)
    try {
      const next = await action()
      setError('')
      setModal(next)
      await load()
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  const create = (name: string) => run(async () => {
    const projects = await listProjects()
    const project = projects.find((p) => p.name === projectName) ?? projects[0]
    if (!project) throw new Error('Chưa có dự án nào để gắn khóa.')
    const created = await createKey(name, project.id)
    return { type: 'created', key: created.secret }
  })

  return (
    <>
      <PageHead title="API Keys"
        description="Khóa API dùng để xác thực yêu cầu gửi tới hệ thống qua header X-API-Key. Khóa chỉ hiển thị đầy đủ một lần khi tạo. Không chia sẻ khóa hoặc đặt khóa trong mã chạy ở trình duyệt."
        action={<button type="button" className="dev-btn" onClick={onDocs}>Xem tài liệu API</button>} />

      <div className="dev-toolbar">
        <button type="button" className="dev-btn dev-end" onClick={onUsage}>Xem mức dùng</button>
        <button type="button" className="dev-btn primary" onClick={() => setModal({ type: 'create' })}>+ Tạo khóa API mới</button>
      </div>

      {error && !modal && <p className="dev-error" role="alert">{error}</p>}

      <div className="dev-card dev-table dev-keys">
        <table>
          <thead>
            <tr>
              <th>Tên</th>
              <th style={{ width: 180 }}>Mã theo dõi</th>
              <th style={{ width: 190 }}>Khóa</th>
              <th style={{ width: 110 }}>Ngày tạo</th>
              <th style={{ width: 110 }}>Dùng lần cuối</th>
              <th style={{ width: 56 }}><span className="dev-hidden">Thao tác</span></th>
            </tr>
          </thead>
          <tbody>
            {keys?.map((k) => (
              <tr key={k.id}>
                <td className="dev-name">{k.name}</td>
                <td className="dev-mono">{shortId(k.public_id)}</td>
                <td className="dev-mono">{k.masked_key}</td>
                <td>{formatDate(k.created_at)}</td>
                <td>{formatDate(k.last_used_at)}</td>
                <td>
                  <div className="dev-actions">
                    <button type="button" className="dev-icon" aria-label={`Đổi tên ${k.name}`}
                      onClick={() => setModal({ type: 'rename', target: k })}><img src={pencil} alt="" /></button>
                    <button type="button" className="dev-icon" aria-label={`Thu hồi ${k.name}`}
                      onClick={() => setModal({ type: 'revoke', target: k })}><img src={trash} alt="" /></button>
                  </div>
                </td>
              </tr>
            ))}
            {!keys && <tr><td colSpan={6} className="dev-empty">{error ? 'Không tải được danh sách khóa.' : 'Đang tải…'}</td></tr>}
            {keys?.length === 0 && <tr><td colSpan={6} className="dev-empty">Chưa có khóa nào.</td></tr>}
          </tbody>
        </table>
      </div>

      {modal?.type === 'create' && (
        <Dialog title="Tạo khóa API mới" width={420} onClose={close}>
          <p>Đặt tên để dễ nhận biết khóa.</p>
          <NameForm submit="Tạo khóa" busy={busy} error={error} onCancel={close} onSubmit={create} />
        </Dialog>
      )}
      {modal?.type === 'created' && (
        <Dialog title="Lưu khóa API của bạn" width={480} onClose={close}>
          <p>Đây là lần duy nhất khóa được hiển thị đầy đủ. Hãy sao chép và lưu ở nơi an toàn, ví dụ biến môi trường trên máy chủ.</p>
          <div className="dev-newkey">
            <span className="dev-mono">{modal.key}</span>
            <CopyButton text={modal.key} icon={copy} />
          </div>
          <div className="dev-dialog-actions">
            <button type="button" className="dev-btn primary" onClick={close}>Tôi đã lưu khóa</button>
          </div>
        </Dialog>
      )}
      {modal?.type === 'rename' && (
        <Dialog title="Đổi tên khóa API" width={380} onClose={close}>
          <NameForm submit="Lưu" initial={modal.target.name} busy={busy} error={error} onCancel={close}
            onSubmit={(name) => run(async () => { await renameKey(modal.target.id, name); return null })} />
        </Dialog>
      )}
      {modal?.type === 'revoke' && (
        <Dialog title="Thu hồi khóa API" width={400} onClose={close}>
          <p className="dev-strong">
            Khóa "{modal.target.name}" sẽ bị vô hiệu ngay. Mọi yêu cầu dùng khóa này bị từ chối, hệ thống đang phụ thuộc
            vào nó có thể ngừng hoạt động. Không thể khôi phục.
          </p>
          {error && <p className="dev-error" role="alert">{error}</p>}
          <div className="dev-dialog-actions">
            <button type="button" className="dev-btn" onClick={close}>Hủy</button>
            <button type="button" className="dev-btn danger" disabled={busy}
              onClick={() => run(async () => { await revokeKey(modal.target.id); return null })}>Thu hồi</button>
          </div>
        </Dialog>
      )}
    </>
  )
}

function NameForm({ initial = '', submit, busy, error, onSubmit, onCancel }: {
  initial?: string
  submit: string
  busy: boolean
  error: string
  onSubmit: (name: string) => void
  onCancel: () => void
}) {
  const [name, setName] = useState(initial)
  const send = (e: SubmitEvent) => {
    e.preventDefault()
    if (name.trim()) onSubmit(name.trim())
  }
  return (
    <form onSubmit={send}>
      <label>
        Tên khóa
        <input value={name} onChange={(e) => setName(e.target.value)} maxLength={60} required />
      </label>
      {error && <p className="dev-error" role="alert">{error}</p>}
      <div className="dev-dialog-actions">
        <button type="button" className="dev-btn" onClick={onCancel}>Hủy</button>
        <button type="submit" className="dev-btn primary" disabled={!name.trim() || busy}>{submit}</button>
      </div>
    </form>
  )
}
